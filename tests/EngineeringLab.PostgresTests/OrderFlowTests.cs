using EngineeringLab.Messaging;
using Npgsql;
using Testcontainers.PostgreSql;

namespace EngineeringLab.PostgresTests;

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17.9-alpine")
        .WithPassword(Guid.NewGuid().ToString("N"))
        .Build();

    public async Task InitializeAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        await _database.StartAsync(timeout.Token);
    }

    public Task DisposeAsync() => _database.DisposeAsync().AsTask();

    public async Task<NpgsqlDataSource> CreateIsolatedDataSourceAsync()
    {
        var settings = new NpgsqlConnectionStringBuilder(_database.GetConnectionString());
        string schema = $"case_{Guid.NewGuid():N}";
        await using var admin = NpgsqlDataSource.Create(settings.ConnectionString);
        await using var create = admin.CreateCommand($"CREATE SCHEMA {schema}");
        await create.ExecuteNonQueryAsync();
        settings.SearchPath = schema;
        return NpgsqlDataSource.Create(settings.ConnectionString);
    }
}

public sealed class OrderFlowTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    [Fact]
    public async Task Concurrent_retries_create_one_order_and_one_event()
    {
        await using var data = await fixture.CreateIsolatedDataSourceAsync();
        var flow = new OrderFlow(data);
        await flow.InitializeAsync();
        Guid id = Guid.NewGuid();
        bool[] outcomes = await Task.WhenAll(flow.PlaceAsync(id, 499), flow.PlaceAsync(id, 499));
        Assert.Single(outcomes, inserted => inserted);
        await Assert.ThrowsAsync<InvalidOperationException>(() => flow.PlaceAsync(id, 599));

        var published = new List<OrderPlaced>();
        Assert.Equal(1, await flow.RelayBatchAsync(10, (message, _) =>
        {
            published.Add(message);
            return Task.CompletedTask;
        }));
        Assert.Equal(new OrderPlaced(id, id, 499), Assert.Single(published));
        Assert.Equal(0, await flow.RelayBatchAsync(10, (_, _) => throw new InvalidOperationException()));
    }

    [Fact]
    public async Task A_crash_after_delivery_replays_the_message_without_reapplying_the_effect()
    {
        await using var data = await fixture.CreateIsolatedDataSourceAsync();
        var flow = new OrderFlow(data);
        await flow.InitializeAsync();
        Guid id = Guid.NewGuid();
        await flow.PlaceAsync(id, 1299);
        Assert.Null(await flow.FindReceiptAsync(id));

        await Assert.ThrowsAsync<IOException>(() => flow.RelayBatchAsync(10, async (message, token) =>
        {
            Assert.True(await flow.ApplyReceiptAsync(message, token));
            throw new IOException("Lost delivery acknowledgement before marking the outbox.");
        }));
        Assert.Equal(1299, await flow.FindReceiptAsync(id));

        Assert.Equal(1, await flow.RelayBatchAsync(10, async (message, token) =>
        {
            Assert.Equal(id, message.EventId);
            Assert.False(await flow.ApplyReceiptAsync(message, token));
        }));
        Assert.Equal(1299, await flow.FindReceiptAsync(id));
        Assert.Equal(0, await flow.RelayBatchAsync(10, (_, _) => throw new InvalidOperationException()));
    }

    [Fact]
    public async Task Concurrent_delivery_applies_the_receipt_once()
    {
        await using var data = await fixture.CreateIsolatedDataSourceAsync();
        var flow = new OrderFlow(data);
        await flow.InitializeAsync();
        var message = new OrderPlaced(Guid.NewGuid(), Guid.NewGuid(), 199);

        bool[] outcomes = await Task.WhenAll(flow.ApplyReceiptAsync(message), flow.ApplyReceiptAsync(message));

        Assert.Single(outcomes, applied => applied);
        Assert.Equal(199, await flow.FindReceiptAsync(message.OrderId));
    }

    [Fact]
    public async Task A_failed_consumer_effect_rolls_back_the_inbox_claim()
    {
        await using var data = await fixture.CreateIsolatedDataSourceAsync();
        var flow = new OrderFlow(data);
        await flow.InitializeAsync();
        var message = new OrderPlaced(Guid.NewGuid(), Guid.NewGuid(), 0);

        var error = await Assert.ThrowsAsync<PostgresException>(() => flow.ApplyReceiptAsync(message));
        Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
        Assert.Null(await flow.FindReceiptAsync(message.OrderId));
        Assert.True(await flow.ApplyReceiptAsync(message with { TotalCents = 299 }));
    }

    [Fact]
    public async Task A_failed_outbox_write_rolls_back_the_order()
    {
        await using var data = await fixture.CreateIsolatedDataSourceAsync();
        var flow = new OrderFlow(data);
        await flow.InitializeAsync();
        await using var forceFailure = data.CreateCommand(
            "ALTER TABLE outbox ADD CONSTRAINT reject_test_total CHECK (total_cents <> 111)");
        await forceFailure.ExecuteNonQueryAsync();
        Guid id = Guid.NewGuid();

        var error = await Assert.ThrowsAsync<PostgresException>(() => flow.PlaceAsync(id, 111));
        Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
        Assert.True(await flow.PlaceAsync(id, 112));
    }
}
