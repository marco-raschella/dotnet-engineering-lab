# High-concurrency booking

[System design and case studies](README.md) · [Engineering Lab](../../README.md)

An event opens sales for a limited pool of seats. A burst can hit one event while traffic to other events stays low. Confirmed bookings plus unexpired holds must never exceed capacity. The calendar and search results can show slightly old availability. The confirmation path needs an authoritative answer.

## Decisions and write path

For unassigned seats, use one inventory row per event or capacity bucket and reserve via a conditional update in a short transaction. Insert the hold and record the request's idempotency key in that same transaction. For assigned seats, model active ownership at seat granularity with a database constraint or one row per seat. When a request needs several seats, lock them in a stable order and commit all of them together.

Model hold expiry, payment and confirmation as state transitions. Use database time when deciding expiry, and make release and confirmation conditional on the same hold version or status. Define whether confirmation eligibility is evaluated when its database transition is admitted or requires a stronger timing guarantee. A cleanup worker and customer confirmation can race. Only the winning transition may change capacity. If payment succeeds after a hold expires, reconcile the payment and return funds or route the case for review.

## Failure, cost and alternatives

| Scenario | Decision |
| --- | --- |
| A successful reserve times out at the client | Replay the original result with the same key. Keep the key scoped to the caller and command. |
| One event dominates database writes | Measure lock wait and retry rates by event. Limit admission to that event and preserve capacity for other events. |
| Availability cache stays stale | Treat availability as advisory. Confirm against the database and surface the actual result to the client. |
| Worker dies while expiring holds | Reclaim eligible holds in small batches. Make the release conditional so replay preserves totals. |

A single writer per event can provide predictable ordering and remove write races inside that event. It also introduces queue lag, failover and ownership concerns. Splitting capacity into independently assigned buckets limits contention at the cost of fragmentation and a rebalancing policy. Use the [API lab](../web-apis/conditional-writes.md) to reproduce stale updates and the [EF Core lab](../ef-core/optimistic-concurrency.md) to inspect optimistic conflict behavior.

## Interview discussion

**Would replacing a transaction with a cache lock make the last seat safe?** Correctness would depend on a lease holder staying current. A pause can let a second holder acquire the lease, after which the first can resume. Enforce the invariant at the authoritative write or require fencing that the authoritative store validates.

[PostgreSQL row locking](https://www.postgresql.org/docs/17/explicit-locking.html) · [Transaction isolation](https://www.postgresql.org/docs/17/transaction-iso.html)
