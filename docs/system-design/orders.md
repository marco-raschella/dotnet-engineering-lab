# Event-driven order processing

[.NET Engineering Lab](../../README.md) · Hypothetical design

Accept an order even when email, analytics or the search projection is slow. Clients need an authoritative accepted or rejected response. Fulfillment and read models may advance later, within an explicit lag target. Participants own their writes and exchanges can be duplicated.

## Decisions

Commit the order and its outbox event together. The relay publishes to a broker and marks the event after durable acknowledgement. Consumers persist their inbox identity and local update together. Use a distinct event ID per committed transition, an aggregate ID, an aggregate version and a schema version. Route by order when ordered processing is needed and define how each consumer handles gaps and old events. A projection can return the last applied version so clients can tell whether it has caught up.

Sending email or charging a card needs a separate durable intent and an idempotent provider reference where supported. A consumer which cannot deserialize an event should preserve its identity, error and original envelope in a quarantine workflow with a controlled replay path. Avoid unbounded retries on invalid messages.

```mermaid
sequenceDiagram
    participant API as Order API
    participant DB as Order database
    participant R as Outbox relay
    participant B as Broker
    participant C as Projection consumer
    participant P as Projection database
    API->>DB: Commit order and outbox together
    DB-->>API: Committed
    R->>DB: Read pending event
    R->>B: Publish event with order ID and version
    B-->>R: Durable acknowledgement
    par Record publication
        R->>DB: Mark outbox event delivered
    and Apply delivery
        B->>C: Deliver or redeliver event
        C->>P: Commit inbox claim and projection update
        P-->>C: Committed
        C-->>B: Acknowledge delivery
    end
```

Each acknowledgement follows its own durable write. A relay crash after broker acknowledgement can repeat publication. If the consumer crashes before acknowledging delivery, its inbox protects the committed projection on redelivery.

## Failure and performance

| Signal | Response |
| --- | --- |
| Oldest pending outbox event grows | Check broker latency and relay errors. Scale publishers along independent partitions and protect order placement from relay saturation. |
| Projected state trails the write | Read canonical order state for clients that require immediate confirmation. Measure projection lag and expose progress. |
| New schema breaks old consumers | Prefer backward-compatible changes and upgrade consumers before publishers where needed. Keep replay examples for old versions. |

Polling is relatively easy to operate with a partial index on pending rows. Change-data capture can reduce polling load and provides a log-derived source, while adding connector, permissions, retention and recovery requirements. A read model rebuilt by replay needs sufficient event retention or a snapshot procedure. [Run the PostgreSQL lab](../distributed-systems/outbox.md) to observe the acknowledgement gap.

Broker partitions preserve append order under the broker’s contract. Relays can publish out of order, and parallel consumers or quarantine replay can apply events out of order. If the next version is missing, park the later event and recover the gap before advancing a projection that depends on every transition.

[Transactional outbox example](https://learn.microsoft.com/en-us/azure/architecture/databases/guide/transactional-outbox-cosmos) · [Publisher-subscriber pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/publisher-subscriber)
