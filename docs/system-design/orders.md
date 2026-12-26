# Event-driven order processing

[System design and case studies](README.md) · [Engineering Lab](../../README.md)

Accept an order even when email, analytics or the search projection is slow. Clients need an authoritative accepted or rejected response. Fulfillment and read models may advance later, within an explicit lag target. Participants own their writes and exchanges can be duplicated.

## Decisions

Commit the order and its outbox event together. The relay publishes to a broker and marks the event after durable acknowledgement. Consumers persist their inbox identity and local update together. Use a distinct event ID per committed transition, an aggregate ID, an aggregate version and a schema version. Route by order when ordered processing is needed and define how each consumer handles gaps and old events. A projection can return the last applied version so clients can tell whether it has caught up.

A relay can restart after publication. Deduplication protects transactional consumer effects. Sending email or charging a card needs a separate durable intent and an idempotent provider reference where supported. A consumer which cannot deserialize an event should preserve its identity, error and original envelope in a quarantine workflow with a controlled replay path. Avoid unbounded retries on invalid messages.

## Failure and performance

| Signal | Response |
| --- | --- |
| Oldest pending outbox event grows | Check broker latency and relay errors. Scale publishers along independent partitions and protect order placement from relay saturation. |
| Projected state trails the write | Read canonical order state for clients that require immediate confirmation. Measure projection lag and expose progress. |
| New schema breaks old consumers | Prefer backward-compatible changes and upgrade consumers before publishers where needed. Keep replay examples for old versions. |

Polling is relatively easy to operate with a partial index on pending rows. Change-data capture can reduce polling load and provides a log-derived source, while adding connector, permissions, retention and recovery requirements. A read model rebuilt by replay needs sufficient event retention or a snapshot procedure. [Run the PostgreSQL lab](../distributed-systems/outbox.md) to observe the acknowledgement gap.

## Interview discussion

**The broker preserves partition order. Why would the projection still need a version?** Parallel handling, dead-letter replay and redelivery can change application order. Version checks let consumers detect stale updates and gaps under the delivery behavior they actually allow.

[Transactional outbox example](https://learn.microsoft.com/en-us/azure/architecture/databases/guide/transactional-outbox-cosmos) · [Publisher-subscriber pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/publisher-subscriber)
