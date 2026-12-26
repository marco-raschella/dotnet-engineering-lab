# Transactional outbox and idempotent consumption

[Distributed systems and microservices](README.md) · [Engineering Lab](../../README.md)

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

## Transaction and retry mechanics

A repeated command uses `INSERT ... ON CONFLICT DO NOTHING` on the order's primary key. At PostgreSQL Read Committed, a competing insert can lose to a row that was invisible to its statement snapshot. The next statement gets a fresh snapshot and can check the committed amount. Reusing a key for a different amount fails. The example keeps orders indefinitely. A real deduplication retention policy needs to account for client retries and replay.

The relay reads and materializes a bounded batch, closes the reader, calls the publish callback, then marks delivery. The callback is a direct stand-in for transport and runs against a separate set of consumer tables in the same demo database. The consumer inserts its inbox claim and writes the receipt in one SQL statement using a data-modifying CTE. If the effect fails, the claim rolls back. If a broker supplies the callback, it should return only after durable acceptance. A consumer should acknowledge only after durable application of its own effect.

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

## Trade-offs and interview discussion

**Two relays see the same pending row. What keeps the receipt correct?** Both can publish. The database uniqueness constraint on the consumer's inbox serializes the duplicate claim, and the receipt only changes for the successful claim. Per-event deduplication assumes the event ID always identifies the same immutable payload. Applying an effect in an external service requires that service's idempotency support or a separate workflow.

**What breaks when traffic increases?** Polling adds query load, a batch adds delivery delay, and a repeatedly failing first event can delay later rows in this implementation. Track the oldest pending row, unexpected duplicate rates and end-to-end projection lag. Add scheduled retries, failure quarantine and claim leases before scaling many relays. `SKIP LOCKED` can help claim work in a short transaction, followed by a lease for long-running delivery. Change-data capture is an alternative with a different operational burden.

**Is timestamp ordering enough for updates to the same aggregate?** Clock timestamps reflect insertion time, while transactions may commit out of order. Retries and multiple workers also change delivery order. Use an aggregate version and make gap handling, duplicate handling and projection repair explicit.

[PostgreSQL INSERT](https://www.postgresql.org/docs/17/sql-insert.html) · [Read Committed isolation](https://www.postgresql.org/docs/17/transaction-iso.html) · [Outbox pattern example](https://learn.microsoft.com/en-us/azure/architecture/databases/guide/transactional-outbox-cosmos) · [PostgreSQL Testcontainers](https://dotnet.testcontainers.org/modules/postgres/)
