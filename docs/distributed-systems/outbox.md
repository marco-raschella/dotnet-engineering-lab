# Transactional outbox and idempotent consumption

[.NET Engineering Lab](../../README.md)

A checkout may commit successfully and then crash before publishing `OrderPlaced`. Publishing before commit creates the opposite failure: consumers can see an order that later rolls back. The [PostgreSQL implementation](../../src/EngineeringLab.Messaging/OrderFlow.cs) writes the order and its outbox row in one Read Committed transaction. The order ID doubles as the command and event ID for this single-event model.

```mermaid
sequenceDiagram
    participant C as Checkout
    participant P as Producer tables
    participant R as Relay
    participant S as Consumer tables
    C->>P: Commit order and outbox row
    R->>P: Read pending batch
    R->>S: Deliver event, then commit inbox and receipt
    Note over R,S: Simulated failure before the relay marks delivery
    R->>P: Read pending batch again
    R->>S: Replay same event ID
    S-->>R: Inbox already contains event ID
    R->>P: Mark delivered
```

The runnable lab uses a callback and one PostgreSQL instance. The [order processing case study](../system-design/orders.md) adds a broker, independent stores and projection versioning.

## Transaction and retry mechanics

A repeated command uses `INSERT ... ON CONFLICT DO NOTHING` on the order's primary key. At PostgreSQL Read Committed, a competing insert can lose to a row that was invisible to its statement snapshot. The next statement gets a fresh snapshot and can check the committed amount. Reusing a key for a different amount fails. The example keeps orders indefinitely. A real deduplication retention policy needs to account for client retries and replay.

The relay reads and materializes a bounded batch, closes the reader, calls the publish callback, then marks delivery. The consumer inserts its inbox claim and writes the receipt in one SQL statement using a data-modifying CTE. If the effect fails, the claim rolls back. If a broker supplies the callback, it should return only after durable acceptance. A consumer should acknowledge only after durable application of its own effect.

## Run the lab

Use a disposable local password and a Docker runtime. The Compose database listens on loopback. Set `LAB_POSTGRES_PORT` before starting it if port 54329 is occupied.

```bash
export LAB_POSTGRES_PASSWORD="$(openssl rand -hex 16)"
docker compose up -d --wait
export LAB_POSTGRES="Host=127.0.0.1;Port=${LAB_POSTGRES_PORT:-54329};Database=engineering_lab;Username=lab;Password=$LAB_POSTGRES_PASSWORD"
dotnet run --project src/EngineeringLab.Messaging
docker compose down --volumes
unset LAB_POSTGRES LAB_POSTGRES_PASSWORD
```

The demo prints the absence of a receipt before the relay and the persisted amount afterward. Cleanup removes the demo database volume. Run the [Testcontainers tests](../../tests/EngineeringLab.PostgresTests/OrderFlowTests.cs) separately with `dotnet test tests/EngineeringLab.PostgresTests`. They check retries, both atomic write boundaries and replay after lost acknowledgement.

## Trade-offs and limitations

Two relays can publish the same pending row. The inbox uniqueness constraint makes the receipt change once for that event ID and assumes the ID always identifies the same immutable payload. External side effects require a separate idempotency contract.

Polling adds query load and a repeatedly failing event can delay later rows. Track oldest pending age and projection lag. Scheduled retries, quarantine and short claim transactions with leases can support multiple relays. Change-data capture shifts the operational cost to connector availability and log retention.

Insertion timestamps do not establish commit or delivery order. A stream with multiple updates per order needs an aggregate version and explicit handling of duplicates, gaps and projection repair.

[PostgreSQL INSERT](https://www.postgresql.org/docs/17/sql-insert.html) · [Read Committed isolation](https://www.postgresql.org/docs/17/transaction-iso.html) · [Outbox pattern example](https://learn.microsoft.com/en-us/azure/architecture/databases/guide/transactional-outbox-cosmos) · [PostgreSQL Testcontainers](https://dotnet.testcontainers.org/modules/postgres/)
