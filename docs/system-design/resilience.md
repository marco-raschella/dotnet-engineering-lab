# Resilient microservices

[System design and case studies](README.md) · [Engineering Lab](../../README.md)

An order details endpoint depends on shipping estimates and an authoritative order service. Details should remain available during a shipping dependency outage. Authenticated access and order state still require an authoritative response. The same downstream connection pool serves other endpoints.

## Decision

Give the incoming request a total deadline and pass the remaining budget to downstream calls. Bound concurrent calls per dependency so a pool of slow requests cannot consume all capacity. Retry transient failures within the remaining budget and only on an operation with safe replay semantics. If several layers each retry, the number of downstream attempts can multiply. Choose a retry owner, bound attempts and add jitter.

Use a circuit breaker to short-circuit calls during repeated dependency failure, then probe recovery. A breaker protects the dependency and returns promptly while open. A bulkhead protects other workloads from consuming the same capacity. If shipping estimates fail, return order details with an explicit unavailable field or a bounded-stale estimate when the contract allows it. Propagate cancellation to make reclaiming capacity possible.

## Failure, alternatives and observability

During a partial outage, inspect per-dependency latency, timeouts, open-circuit duration, rejected work and attempts per request. A successful client response can hide an expensive retry pattern. Keep enough tracing context to distinguish deadline expiry, rejection and invalid input. A batch or an asynchronous refresh can remove request-path fan-out when eventual freshness is acceptable. Additional replicas help with CPU-bound saturation and may worsen pressure on a shared failing dependency.

## Interview discussion

**The team wants to turn every timeout into a retry. Which requests get a different policy?** Writes with unknown outcomes need an idempotency contract or a status lookup before another attempt. Reads can be replayable and still overload a slow dependency, so retry within a deadline and budget. Permanent validation or authorization failures should complete without retries.

**Can a circuit breaker replace an admission limit?** While closed, it still allows concurrent calls. Use an admission limit to cap concurrency from the start, and the breaker to shorten failures once the dependency crosses the configured failure threshold.

[HTTP resilience in .NET](https://learn.microsoft.com/en-us/dotnet/core/resilience/http-resilience) · [Circuit breaker pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/circuit-breaker) · [Bulkhead pattern](https://learn.microsoft.com/en-us/azure/architecture/patterns/bulkhead)
