using System.Data;
using Npgsql;

namespace EngineeringLab.Messaging;

public sealed record OrderPlaced(Guid EventId, Guid OrderId, int TotalCents);

public sealed class OrderFlow(NpgsqlDataSource dataSource)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await using var command = dataSource.CreateCommand("""
            CREATE TABLE IF NOT EXISTS orders (
                id uuid PRIMARY KEY,
                total_cents integer NOT NULL CHECK (total_cents > 0)
            );
            CREATE TABLE IF NOT EXISTS outbox (
                event_id uuid PRIMARY KEY,
                order_id uuid NOT NULL REFERENCES orders (id),
                total_cents integer NOT NULL CHECK (total_cents > 0),
                inserted_at timestamptz NOT NULL DEFAULT clock_timestamp(),
                delivered_at timestamptz
            );
            CREATE INDEX IF NOT EXISTS pending_outbox ON outbox (inserted_at, event_id)
                WHERE delivered_at IS NULL;
            CREATE TABLE IF NOT EXISTS inbox (event_id uuid PRIMARY KEY);
            CREATE TABLE IF NOT EXISTS order_receipts (
                order_id uuid PRIMARY KEY,
                total_cents integer NOT NULL CHECK (total_cents > 0)
            );
            """);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    // For this single-command flow, the client supplies the order ID and it doubles as the event ID.
    public async Task<bool> PlaceAsync(Guid orderId, int totalCents, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(totalCents);
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        await using var insert = new NpgsqlCommand("""
            INSERT INTO orders (id, total_cents) VALUES (@id, @total)
            ON CONFLICT (id) DO NOTHING
            """, connection, transaction);
        insert.Parameters.AddWithValue("id", orderId);
        insert.Parameters.AddWithValue("total", totalCents);
        if (await insert.ExecuteNonQueryAsync(cancellationToken) == 0)
        {
            // At Read Committed this second statement can see the committed conflicting row.
            await using var existing = new NpgsqlCommand(
                "SELECT total_cents FROM orders WHERE id = @id", connection, transaction);
            existing.Parameters.AddWithValue("id", orderId);
            if (await existing.ExecuteScalarAsync(cancellationToken) is not int original || original != totalCents)
            {
                throw new InvalidOperationException("An order ID cannot be reused for a different command.");
            }

            await transaction.CommitAsync(cancellationToken);
            return false;
        }

        await using var outbox = new NpgsqlCommand("""
            INSERT INTO outbox (event_id, order_id, total_cents) VALUES (@id, @id, @total)
            """, connection, transaction);
        outbox.Parameters.AddWithValue("id", orderId);
        outbox.Parameters.AddWithValue("total", totalCents);
        await outbox.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<int> RelayBatchAsync(
        int batchSize,
        Func<OrderPlaced, CancellationToken, Task> publish,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchSize);
        ArgumentNullException.ThrowIfNull(publish);

        var pending = new List<OrderPlaced>();
        await using (var select = dataSource.CreateCommand("""
            SELECT event_id, order_id, total_cents
            FROM outbox WHERE delivered_at IS NULL
            ORDER BY inserted_at, event_id LIMIT @limit
            """))
        {
            select.Parameters.AddWithValue("limit", batchSize);
            await using var reader = await select.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                pending.Add(new OrderPlaced(reader.GetGuid(0), reader.GetGuid(1), reader.GetInt32(2)));
            }
        }

        foreach (OrderPlaced message in pending)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await publish(message, cancellationToken);
            await using var mark = dataSource.CreateCommand("""
                UPDATE outbox SET delivered_at = clock_timestamp()
                WHERE event_id = @event AND delivered_at IS NULL
                """);
            mark.Parameters.AddWithValue("event", message.EventId);
            await mark.ExecuteNonQueryAsync(cancellationToken);
        }

        return pending.Count;
    }

    public async Task<bool> ApplyReceiptAsync(OrderPlaced message, CancellationToken cancellationToken = default)
    {
        // The inbox claim and the projection share the atomicity of one SQL statement.
        await using var command = dataSource.CreateCommand("""
            WITH accepted AS (
                INSERT INTO inbox (event_id) VALUES (@event)
                ON CONFLICT (event_id) DO NOTHING
                RETURNING event_id
            )
            INSERT INTO order_receipts (order_id, total_cents)
            SELECT @order_id, @total FROM accepted
            """);
        command.Parameters.AddWithValue("event", message.EventId);
        command.Parameters.AddWithValue("order_id", message.OrderId);
        command.Parameters.AddWithValue("total", message.TotalCents);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<int?> FindReceiptAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        await using var command = dataSource.CreateCommand("SELECT total_cents FROM order_receipts WHERE order_id = @id");
        command.Parameters.AddWithValue("id", orderId);
        return (int?)await command.ExecuteScalarAsync(cancellationToken);
    }
}
