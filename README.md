# .NET Engineering Lab

[![Build and test](https://github.com/marco-raschella/dotnet-engineering-lab/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/marco-raschella/dotnet-engineering-lab/actions/workflows/ci.yml?query=branch%3Amain)

Practical .NET engineering experiments, architectural patterns, performance benchmarks and distributed system designs by **Marco Raschella**, Senior .NET Software Engineer. The examples show how design decisions hold up under stale writes, duplicate delivery, overload and allocation pressure.

## Selected engineering implementations

| Implementation | What it demonstrates |
| --- | --- |
| [Booking invariants and boundaries](docs/architecture/booking-boundaries.md) | Keep capacity rules in the domain and serialize writes per booking. |
| [Conditional writes in ASP.NET Core](docs/web-apis/conditional-writes.md) | Prevent competing clients from overwriting state using strong ETags and atomic precondition checks. |
| [Optimistic concurrency in EF Core](docs/ef-core/optimistic-concurrency.md) | Roll back a stale batch and reevaluate the command against current stock. |
| [PostgreSQL transactional outbox](docs/distributed-systems/outbox.md) | Commit an order with its event and replay a delivery without duplicating the receipt. |
| [Bounded asynchronous work](docs/concurrency/bounded-work.md) | Apply backpressure with channels and coordinate cancellation across workers. |
| [Frame parsing benchmark](docs/performance/frame-parsing.md) | Compare elapsed time and managed allocations for string splitting and span slicing. |
| [Tenant-scoped reservation keys](docs/csharp/equality.md) | Preserve lookup correctness with immutable composite keys and intentional equality. |
| [Peak occupancy from reservation intervals](docs/algorithms/peak-occupancy.md) | Compute historical capacity demand without counting simultaneous departures and arrivals twice. |

## Architectural case studies

These hypothetical designs state their assumptions, compare alternatives and describe recovery when a dependency fails.

| Case study | Design decision |
| --- | --- |
| [High-concurrency booking](docs/system-design/booking.md) | Preserve capacity across competing holds, expiry and confirmation. |
| [Event-driven order processing](docs/system-design/orders.md) | Set delivery and ordering guarantees for a broker-backed projection. |
| [Inventory and payment saga](docs/system-design/consistency.md) | Persist uncertain outcomes and reconcile before finalizing compensation. |
| [Reliable background jobs](docs/system-design/jobs.md) | Recover expired leases while preventing duplicate side effects. |
| [Distributed caching](docs/system-design/caching.md) | Handle stale refills and bound origin load during a cache outage. |
| [Resilient service calls](docs/system-design/resilience.md) | Allocate deadlines and concurrency across required and optional dependencies. |
| [Wallet and transaction processing](docs/system-design/wallet.md) | Preserve balanced ledger entries and recover from uncertain settlement. |

## Technologies and engineering practices

.NET 10, C# 14, ASP.NET Core Minimal APIs, EF Core with SQLite, and PostgreSQL with Npgsql. xUnit covers domain rules, HTTP contracts, relational rollback and message replay. Testcontainers runs the PostgreSQL tests against a real database. BenchmarkDotNet compares equivalent parser workloads, and GitHub Actions checks documentation links, locked dependencies, the Release build and all test suites.

## Run and test

Use the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0), Python 3.9 or newer and a running Docker-compatible engine for the PostgreSQL tests. From the repository root, run:

```bash
dotnet restore EngineeringLab.slnx --locked-mode
dotnet build EngineeringLab.slnx -c Release --no-restore
dotnet test EngineeringLab.slnx -c Release --no-build --no-restore
python3 scripts/check_links.py
```

The PostgreSQL suite starts its own container on an ephemeral host port. Without a container engine, run the [unit](tests/EngineeringLab.UnitTests/) and [HTTP and SQLite integration](tests/EngineeringLab.IntegrationTests/) projects individually with `dotnet test`.

```bash
dotnet run --project src/EngineeringLab.Demos -- channels
dotnet run --project src/EngineeringLab.Api -- --urls http://127.0.0.1:5080
dotnet run -c Release --project benchmarks/EngineeringLab.Benchmarks -- --filter '*FrameParsingBenchmarks*'
```

See the [booking API requests](docs/web-apis/conditional-writes.md#run-the-lab) and the [PostgreSQL messaging setup](docs/distributed-systems/outbox.md#run-the-lab) for complete examples. Measure benchmarks on your own machine and record the runtime, platform and workload when sharing results.

## Author

**Marco Raschella**, Senior .NET Software Engineer

[Website](https://marcoraschella.com) · [LinkedIn](https://www.linkedin.com/in/marco-raschella/) · [GitHub](https://github.com/marco-raschella)

[MIT License](LICENSE)
