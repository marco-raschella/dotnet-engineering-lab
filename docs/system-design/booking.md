# High-concurrency booking

[.NET Engineering Lab](../../README.md) · Hypothetical design

An event opens sales for a limited pool of seats. A burst can hit one event while traffic to other events stays low. Confirmed bookings plus unexpired holds must never exceed capacity. The calendar and search results can show slightly old availability. The confirmation path needs an authoritative answer.

## Decisions and write path

For unassigned seats, use one inventory row per event or capacity bucket and reserve via a conditional update in a short transaction. Insert the hold and record the request's idempotency key in that same transaction. For assigned seats, model active ownership at seat granularity with a database constraint or one row per seat. When a request needs several seats, lock them in a stable order and commit all of them together.

Model hold expiry, payment and confirmation as state transitions. Use database time when deciding expiry, and make release and confirmation conditional on the same hold version or status. Define whether confirmation eligibility is evaluated when its database transition is admitted or requires a stronger timing guarantee. A cleanup worker and customer confirmation can race. Only the winning transition may change capacity. If payment succeeds after a hold expires, reconcile the payment and return funds or route the case for review.

```mermaid
stateDiagram-v2
    [*] --> Held: reserve capacity and persist hold
    Held --> Confirmed: atomically confirm a valid hold
    Held --> Expired: expire hold and release capacity
    Confirmed --> [*]
    Expired --> [*]
```

Confirmation and expiry compete to transition the same hold. If expiry wins, a later payment result goes through reconciliation.

## Failure, cost and alternatives

| Scenario | Decision |
| --- | --- |
| A successful reserve times out at the client | Replay the original result with the same key. Keep the key scoped to the caller and command. |
| One event dominates database writes | Measure lock wait and retry rates by event. Limit admission to that event and preserve capacity for other events. |
| Availability cache stays stale | Treat availability as advisory. Confirm against the database and surface the actual result to the client. |
| Worker dies while expiring holds | Reclaim eligible holds in small batches. Make the release conditional so replay preserves totals. |

A single writer per event can provide predictable ordering and remove write races inside that event. It also introduces queue lag, failover and ownership concerns. Splitting capacity into independently assigned buckets limits contention at the cost of fragmentation and a rebalancing policy. Use the [API lab](../web-apis/conditional-writes.md) to reproduce stale updates and the [EF Core lab](../ef-core/optimistic-concurrency.md) to inspect optimistic conflict behavior.

## Operational limits

A lease can expire while its holder is paused. Protect the final seat at the authoritative write boundary or require the store to enforce fencing tokens.

[PostgreSQL row locking](https://www.postgresql.org/docs/17/explicit-locking.html) · [Transaction isolation](https://www.postgresql.org/docs/17/transaction-iso.html)
