# .NET Engineering Lab

A practical reference for senior .NET engineers and software architects. Work through the problems in code, reproduce the failures, and use the design notes to explain where each solution stops being a good fit. The repository targets **.NET 10 and C# 14** and is maintained by Marco Raschella.

## Technical index

| Area | Start with | Engineering question |
| --- | --- | --- |
| [C# language and internals](docs/csharp/README.md) | [Record equality and dictionary keys](docs/csharp/equality.md) | Which parts of a key can change once it enters a hash table? |
| [CLR, memory and performance](docs/performance/README.md) | [Parsing, spans and allocations](docs/performance/frame-parsing.md) | Will allocating fewer objects matter for this workload? |
| [Asynchrony and concurrency](docs/concurrency/README.md) | [Bounded work with channels](docs/concurrency/bounded-work.md) | Where should overload show up when producers exceed consumer capacity? |
| [ASP.NET Core and Web APIs](docs/web-apis/README.md) | [Conditional writes and problem details](docs/web-apis/conditional-writes.md) | How does a client learn that its version is stale? |
| [Entity Framework Core](docs/ef-core/README.md) | [Optimistic concurrency and rollback](docs/ef-core/optimistic-concurrency.md) | What happens to the rest of a batch when one row conflicts? |
| [Architecture and design patterns](docs/architecture/README.md) | [Booking invariants and boundaries](docs/architecture/booking-boundaries.md) | Which rules belong in the domain, and which belong at a transaction boundary? |
| [Distributed systems and microservices](docs/distributed-systems/README.md) | [Transactional outbox and idempotent consumption](docs/distributed-systems/outbox.md) | What happens if delivery succeeds and the relay fails before marking it? |
| [System design and case studies](docs/system-design/README.md) | [High-concurrency booking](docs/system-design/booking.md) | Where should correctness live when one event becomes a hot key? |
| [Algorithms and data structures](docs/algorithms/README.md) | [Peak occupancy with a sweep line](docs/algorithms/peak-occupancy.md) | How should simultaneous arrivals and departures be ordered? |

## Featured examples

- **A booking API with competing clients.** Start with the domain invariant, then use an HTTP precondition to prevent a stale write. Integration tests exercise concurrent requests, weak validators and capacity conflicts. [API walkthrough](docs/web-apis/conditional-writes.md)
- **Inventory allocation against a real relational provider.** Two contexts read the same stock row. The stale batch rolls back, and a retry reevaluates availability using current state. [EF Core walkthrough](docs/ef-core/optimistic-concurrency.md)
- **A PostgreSQL-backed outbox.** Record an order and event atomically, then replay a delivery after a simulated acknowledgement failure. Testcontainers exercises transaction rollback and durable deduplication. [Messaging walkthrough](docs/distributed-systems/outbox.md)
- **A parser benchmark with matching semantics.** Compare splitting strings with scanning spans across valid and invalid inputs. BenchmarkDotNet records timings and managed allocations on your machine. [Benchmark walkthrough](docs/performance/frame-parsing.md)

## Architectural case studies

The studies are illustrative engineering designs. Their constraints and examples are hypothetical.

| Case | Decision under review |
| --- | --- |
| [Distributed wallet and transaction processing](docs/system-design/wallet.md) | Ledger consistency, replay and reconciliation |
| [Event-driven order processing](docs/system-design/orders.md) | Outbox delivery, ordering and projection lag |
| [High-concurrency booking](docs/system-design/booking.md) | Capacity invariants, holds and contention |
| [Reliable background jobs](docs/system-design/jobs.md) | Leases, stale workers and side effects |
| [Distributed caching](docs/system-design/caching.md) | Staleness, invalidation and hot keys |
| [Eventual consistency and distributed transactions](docs/system-design/consistency.md) | Saga compensation and unknown outcomes |
| [Resilient microservices](docs/system-design/resilience.md) | Deadlines, retries and load isolation |
| [Scalable API design](docs/system-design/scalable-api.md) | Pagination, overload and retryable writes |

## Recommended learning path

1. Trace **correctness within one process** using [equality](docs/csharp/equality.md), [booking rules](docs/architecture/booking-boundaries.md) and the [occupancy sweep](docs/algorithms/peak-occupancy.md).
2. Study **capacity and cost** with [bounded channels](docs/concurrency/bounded-work.md) and the [parser benchmark](docs/performance/frame-parsing.md).
3. Follow **a write across boundaries** using [HTTP preconditions](docs/web-apis/conditional-writes.md), [database concurrency](docs/ef-core/optimistic-concurrency.md) and [event delivery](docs/distributed-systems/outbox.md).
4. Practice **design review** with the [case studies](docs/system-design/README.md). State an invariant, walk through a specific failure, and name the measurements that would change your choice.

## Getting started

Install the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). Start a [Docker-compatible runtime](https://dotnet.testcontainers.org/) for the PostgreSQL tests and messaging demo. Python 3.9 or later is used for the documentation link check.

```bash
dotnet restore EngineeringLab.slnx --locked-mode
dotnet build EngineeringLab.slnx -c Release --no-restore
dotnet test EngineeringLab.slnx -c Release --no-build --no-restore
python3 scripts/check_links.py
```

Run the [unit](tests/EngineeringLab.UnitTests/) and [HTTP/SQLite integration](tests/EngineeringLab.IntegrationTests/) suites individually when working without Docker. The [PostgreSQL suite](tests/EngineeringLab.PostgresTests/) starts its own container and uses an ephemeral host port.

```bash
dotnet run --project src/EngineeringLab.Demos -- channels
dotnet run --project src/EngineeringLab.Api -- --urls http://127.0.0.1:5080
dotnet run -c Release --project benchmarks/EngineeringLab.Benchmarks -- --filter '*FrameParsingBenchmarks*'
```

The console demo accepts `equality`, `parsing`, `channels`, `booking`, `ef` and `occupancy`. See the [messaging setup](docs/distributed-systems/outbox.md#run-the-lab) for the PostgreSQL demo and the [API walkthrough](docs/web-apis/conditional-writes.md#run-the-lab) for requests to try.

## Repository layout

| Path | Contents |
| --- | --- |
| [docs/](docs/) | Study notes, interview questions and architectural case studies |
| [src/](src/) | Domain examples, console entry points, Minimal API, EF Core and PostgreSQL |
| [tests/](tests/) | xUnit tests using in-process HTTP, SQLite and containerized PostgreSQL |
| [benchmarks/](benchmarks/) | BenchmarkDotNet experiments |
| [scripts/](scripts/) | Markdown navigation checks |
| [.github/workflows/](.github/workflows/) | Build and verification on GitHub Actions |

For repository conventions, see [AGENTS.md](AGENTS.md). The project uses the [MIT License](LICENSE).

## Primary references

- [C# language reference](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/) and [.NET runtime source](https://github.com/dotnet/runtime)
- [ASP.NET Core 10](https://learn.microsoft.com/en-us/aspnet/core/?view=aspnetcore-10.0) and [EF Core](https://learn.microsoft.com/en-us/ef/core/)
- [PostgreSQL 17](https://www.postgresql.org/docs/17/) and [Azure Architecture Center patterns](https://learn.microsoft.com/en-us/azure/architecture/patterns/)

## Author

**Marco Raschella**, Senior .NET Software Engineer. [Website](https://marcoraschella.com) · [LinkedIn](https://www.linkedin.com/in/marco-raschella/) · [GitHub](https://github.com/marco-raschella)
