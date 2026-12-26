# .NET Engineering Lab

[![Build and test](https://github.com/marco-raschella/dotnet-engineering-lab/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/marco-raschella/dotnet-engineering-lab/actions/workflows/ci.yml?query=branch%3Amain)

A portfolio of runnable .NET implementations and architecture studies by **Marco Raschella**, Senior .NET Software Engineer. The examples focus on what happens when writes race, messages replay, or a system runs out of capacity.

## Featured implementations

| Project | Engineering decision | Evidence |
| --- | --- | --- |
| [PostgreSQL transactional outbox](docs/distributed-systems/outbox.md) | Commit the order and event together. Apply a replayed event only once at the consumer. | [PostgreSQL rollback and replay tests](tests/EngineeringLab.PostgresTests/OrderFlowTests.cs) |
| [Concurrent booking API](docs/web-apis/conditional-writes.md) | Check the client’s ETag and reserve capacity inside the same critical section. | [HTTP contract and competing requests](tests/EngineeringLab.IntegrationTests/BookingApiTests.cs) |
| [Bounded asynchronous work](docs/concurrency/bounded-work.md) | Bound pending work and worker concurrency independently, and cancel the pipeline on failure. | [Backpressure and cancellation tests](tests/EngineeringLab.UnitTests/BoundedWorkTests.cs) |
| [Allocation-free frame parsing](docs/performance/frame-parsing.md) | Replace splitting with span slices. The measured cases went from 104–136 B to 0 B per parse. | [Measured timings and allocations](docs/performance/frame-parsing.md#measured-results) |

Also in the lab are [EF Core concurrency and batch rollback](docs/ef-core/optimistic-concurrency.md), [booking domain boundaries](docs/architecture/booking-boundaries.md), [tenant-scoped reservation keys](docs/csharp/equality.md) and [peak occupancy](docs/algorithms/peak-occupancy.md).

## Architectural case studies

Hypothetical designs for problems where the right answer depends on the consistency, latency or recovery requirement.

| Case study | Design decision |
| --- | --- |
| [High-concurrency booking](docs/system-design/booking.md) | Preserve capacity across competing holds, expiry and confirmation. |
| [Event-driven order processing](docs/system-design/orders.md) | Set delivery and ordering guarantees for a broker-backed projection. |
| [Inventory and payment saga](docs/system-design/consistency.md) | Persist uncertain outcomes and reconcile before finalizing compensation. |
| [Reliable background jobs](docs/system-design/jobs.md) | Recover expired leases while preventing duplicate side effects. |
| [Distributed caching](docs/system-design/caching.md) | Handle stale refills and bound origin load during a cache outage. |
| [Resilient service calls](docs/system-design/resilience.md) | Allocate deadlines and concurrency across required and optional dependencies. |
| [Wallet and transaction processing](docs/system-design/wallet.md) | Preserve balanced ledger entries and recover from uncertain settlement. |

## Run and test

The solution uses .NET 10 and C# 14, with ASP.NET Core Minimal APIs, EF Core and SQLite, Npgsql and PostgreSQL. The test suites use xUnit and Testcontainers.

Use the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0), Python 3.9 or newer and a running Docker-compatible engine for the PostgreSQL tests. From the repository root, run:

```bash
dotnet restore EngineeringLab.slnx --locked-mode
dotnet build EngineeringLab.slnx -c Release --no-restore
dotnet test EngineeringLab.slnx -c Release --no-build --no-restore
python3 scripts/check_links.py
```

The PostgreSQL suite starts its own container on an ephemeral host port. Without a container engine, run the [unit](tests/EngineeringLab.UnitTests/) and [HTTP and SQLite integration](tests/EngineeringLab.IntegrationTests/) projects individually with `dotnet test`.

Run the [booking API](docs/web-apis/conditional-writes.md#run-the-lab), [PostgreSQL messaging demo](docs/distributed-systems/outbox.md#run-the-lab) or [parser benchmark](docs/performance/frame-parsing.md#reproduce-the-benchmark) using the commands on each project page.

## Author

**Marco Raschella**, Senior .NET Software Engineer

[Website](https://marcoraschella.com) · [LinkedIn](https://www.linkedin.com/in/marco-raschella/) · [GitHub](https://github.com/marco-raschella)

[MIT License](LICENSE)
