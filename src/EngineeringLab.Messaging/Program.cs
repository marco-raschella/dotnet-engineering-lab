using EngineeringLab.Messaging;
using Npgsql;

string? connectionString = Environment.GetEnvironmentVariable("LAB_POSTGRES");
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine("Set LAB_POSTGRES to the lab PostgreSQL connection string.");
    return 1;
}

using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
CancellationToken cancellation = timeout.Token;
await using var dataSource = NpgsqlDataSource.Create(connectionString);
var flow = new OrderFlow(dataSource);
await flow.InitializeAsync(cancellation);

Guid order = Guid.NewGuid();
await flow.PlaceAsync(order, 1299, cancellation);
Console.WriteLine($"Order {order} committed. Receipt before relay: {await flow.FindReceiptAsync(order, cancellation) is null}");
while (await flow.RelayBatchAsync(32, async (message, token) =>
{
    await flow.ApplyReceiptAsync(message, token);
}, cancellation) != 0)
{
    // Drain the local lab database.
}

Console.WriteLine($"Receipt after relay: {await flow.FindReceiptAsync(order, cancellation)} cents");
return 0;
