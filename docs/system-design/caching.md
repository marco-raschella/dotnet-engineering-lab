# Distributed caching

[System design and case studies](README.md) · [Engineering Lab](../../README.md)

A catalog is read often and updated by a separate write path. Browsing can tolerate a stated staleness budget. Checkout must validate price and availability against the authoritative source. Keys must include the dimensions that change the response, such as tenant, locale and representation version.

## Decision and the invalidation race

Start with cache-aside. Fetch from the database on a miss, populate with a TTL and invalidate after a successful database write. A miss can fetch version 1 before a write commits, then refill version 1 after the writer invalidates. TTL limits how long that later refill stays resident under the chosen policy. It cannot guarantee that every read sees a fresh value.

For stricter freshness, use versioned values and compare-and-set writes, or a version namespace whose authority advances with the write. A version comparison must survive deletion to defeat a stale fill after invalidation. Durable invalidation through an outbox can repair crashes between database commit and invalidation, with propagation delay. Short, jittered TTLs avoid synchronized expiration, and request coalescing can collapse misses for one key. A local coalescer covers one process, while fleet-wide coordination carries additional failure modes.

## Failure and alternatives

A cache outage moves load onto the database. Bound fallback concurrency, give catalog reads a latency budget and shed excess work. Serving stale catalog data during failure can be acceptable within a product-defined limit. Keep price admission and authorization checks authoritative. Track hit rate by key class, refresh errors, stale age, hot keys and origin load during a forced cache miss exercise.

A local cache is cheaper to access and easier to deploy, with independently stale copies across instances. A shared cache improves reuse across replicas at the cost of network latency and a new dependency. Negative caching protects the origin from repeated misses, but needs short TTLs or invalidation when a resource appears.

## Interview discussion

**A TTL is ten seconds. Can the team promise that values are at most ten seconds old?** A TTL controls residency after a specific fill. An old replica read or a stalled refill can write stale content later. Bound origin freshness and refill time, propagate versions and account for failure behavior before offering a guarantee.

[Cache-aside pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/cache-aside)
