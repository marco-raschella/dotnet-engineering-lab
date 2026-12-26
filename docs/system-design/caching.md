# Distributed caching

[.NET Engineering Lab](../../README.md) · Hypothetical design

A catalog is read often and updated by a separate write path. Browsing can tolerate a stated staleness budget. Checkout must validate price and availability against the authoritative source. Keys must include the dimensions that change the response, such as tenant, locale and representation version.

## Decision and the invalidation race

Start with cache-aside. Fetch from the database on a miss, populate with a TTL and invalidate after a successful database write. A stalled reader can refill an old value after the writer invalidates the key.

```mermaid
sequenceDiagram
    participant R as Catalog reader
    participant C as Cache
    participant D as Catalog database
    participant W as Catalog writer
    R->>C: Read key
    C-->>R: Miss
    R->>D: Read committed value
    D-->>R: Version 1
    W->>D: Commit version 2
    W->>C: Invalidate key
    R->>C: Refill version 1 with TTL
```

TTL limits residency after the refill. A freshness guarantee also requires bounds on origin lag and refill time.

For stricter freshness, use versioned values and compare-and-set writes, or a version namespace whose authority advances with the write. A version comparison must survive deletion to defeat a stale fill after invalidation. Durable invalidation through an outbox can repair crashes between database commit and invalidation, with propagation delay. Short, jittered TTLs avoid synchronized expiration, and request coalescing can collapse misses for one key. A local coalescer covers one process, while fleet-wide coordination carries additional failure modes.

## Failure and alternatives

A cache outage moves load onto the database. Bound fallback concurrency, give catalog reads a latency budget and shed excess work. Serving stale catalog data during failure can be acceptable within a product-defined limit. Keep price admission and authorization checks authoritative. Track hit rate by key class, refresh errors, stale age, hot keys and origin load during a forced cache miss exercise.

A local cache is cheaper to access and easier to deploy, with independently stale copies across instances. A shared cache improves reuse across replicas at the cost of network latency and a new dependency. Negative caching protects the origin from repeated misses, but needs short TTLs or invalidation when a resource appears.

[Cache-aside pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/cache-aside)
