# System Design and Architectural Case Studies

[Engineering Lab](../../README.md)

These are illustrative designs for review and interview practice. The requirements and scenarios are hypothetical. Where a lab exists, it is linked at the point where its behavior applies.

## From service boundaries to coordinated workflows

1. [Scalable API design](scalable-api.md) · Define contracts, page boundaries and overload behavior.
2. [High-concurrency booking](booking.md) · Defend a scarce resource under contention.
3. [Distributed caching](caching.md) · Set a freshness budget and plan for misses.
4. [Reliable background jobs](jobs.md) · Separate admission, ownership and side effects.
5. [Event-driven order processing](orders.md) · Follow durable event publication through delivery.
6. [Eventual consistency and distributed transactions](consistency.md) · Model intermediate states and compensation.
7. [Resilient microservices](resilience.md) · Budget time and isolate failure.
8. [Distributed wallet and transaction processing](wallet.md) · Reconcile financial invariants through partial failures.

For each review, write down the invariant and its owner first, then walk through a timed-out response, a process crash and what an operator needs to recover.
