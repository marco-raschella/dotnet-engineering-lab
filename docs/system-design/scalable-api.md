# Scalable API design

[System design and case studies](README.md) · [Engineering Lab](../../README.md)

A multi-tenant API serves order lists and accepts write commands. One large tenant can dominate requests. Lists must have bounded cost and stable ordering. Command retries after client timeouts must preserve business intent.

## Contracts and data path

For list reads, use keyset pagination on a total ordering such as `(created_at, id)`, scope every query to the authenticated tenant, and align the index with the tenant, filter and ordering. Keep the sort fields immutable where possible. A cursor can encode the last key and bind the continuation to the effective filters. Treat cursor content as untrusted, validate it and recheck tenant scope. Keyset pagination provides efficient continuation. Strong snapshot semantics across pages require an explicit snapshot or bounded high-water-mark strategy with documented update/delete behavior.

For writes, scope idempotency keys to the tenant and operation, compare a canonical request identity and store the outcome alongside the command. Use [conditional writes](../web-apis/conditional-writes.md) when an operation depends on the caller's observed version. Define a retention window aligned with retry behavior. A completed replay returns the original outcome even if state later changes.

## Overload and trade-offs

Bound page size and query time and choose rate limits aligned with tenant fairness and dependency capacity. Use 429 for clients exceeding a policy and 503 for appropriate service overload conditions. Include retry hints when the server can provide grounded guidance. Track p95 and p99 latency by route and tenant class, page cost, conflict rate and queued work. Avoid high-cardinality tenant identifiers in broadly aggregated metrics.

Offset pagination remains convenient for small datasets and arbitrary page navigation. Large offsets add work and concurrent inserts can shift later pages. Cached read models improve heavy read paths but introduce freshness and replay concerns. A queue or async acceptance can protect request latency during longer writes, with explicit job status and a durable acceptance boundary.

## Interview discussion

**A client resends the same idempotency key but changes the amount. What should happen?** Treat reuse with a different command as a conflict and leave the original outcome intact. Define the canonicalization rules so insignificant transport differences do not become semantic changes.

**The query uses only timestamp as a cursor. Why are records missing?** Several rows can share a timestamp. An exclusive timestamp predicate skips some ties and an inclusive predicate repeats them. Add a unique tie-breaker and express the same lexicographic ordering in the continuation predicate and index.

[EF Core pagination](https://learn.microsoft.com/en-us/ef/core/querying/pagination) · [ASP.NET Core rate limiting](https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit?view=aspnetcore-10.0) · [HTTP semantics](https://www.rfc-editor.org/rfc/rfc9110.html)
