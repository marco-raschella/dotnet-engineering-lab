# Booking invariants and boundaries

[Software architecture and design patterns](README.md) · [Engineering Lab](../../README.md)

The [booking model](../../src/EngineeringLab.Core/Bookings/Booking.cs) owns one rule: reserved seats stay between zero and capacity. It rejects nonpositive requests and preserves state when it cannot satisfy a valid request. Checking against remaining capacity avoids overflowing an addition when a client submits a large value.

## Where decisions live

An aggregate forms a boundary for the application rules that must hold together. This example uses one plain mutable object. An HTTP handler validates the input and translates outcomes to status codes. The [in-process store](../../src/EngineeringLab.Api/BookingStore.cs) serializes each booking's check and mutation and returns a detached snapshot to the handler. The aggregate itself expects exclusive access to its state during changes.

A tempting alternative is to read `Reserved`, check capacity and assign a new value in the HTTP handler. That approach spreads the invariant across callers and creates a time-of-check race if synchronization is inconsistent. A generic repository would also add indirection here while leaving the real question, which state must be written together, unanswered.

## Boundaries and cost

A lock per booking allows work on separate bookings to proceed independently. Contention concentrates on popular IDs, and coordinating under a long-lived lock would delay all operations for that booking. Keep I/O outside the in-process critical section. With multiple processes, move arbitration to a shared durable boundary, such as an atomic update or uniqueness constraint in the database.

Use data-oriented SQL for a simple high-contention counter. A richer aggregate earns its cost when rules interact and the full transition can be tested independently. Larger aggregates increase contention and may broaden the transaction scope. Moving unneeded read models outside the write boundary can reduce that cost.

## Run the lab

```bash
dotnet run --project src/EngineeringLab.Demos -- booking
```

[Unit tests](../../tests/EngineeringLab.UnitTests/CoreTests.cs) check rejection, exact capacity and large input. [HTTP tests](../../tests/EngineeringLab.IntegrationTests/BookingApiTests.cs) exercise the in-process concurrency boundary.

## Interview discussion

**Would adding a repository interface make this safe to scale horizontally?** The deciding contract is atomic validation and mutation at a shared write boundary. A repository interface can support that contract if its implementation preserves it. Independent load and save calls can still interleave.

**Should the store emit a message from inside the lock?** A synchronous remote publish couples booking availability to a dependency and still leaves a gap between the commit and network call. A database-backed design can persist the transition and an outbox record together. The consumer then handles retries using a durable event identity.

[Design a domain model](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/ddd-oriented-microservice) · [C# lock statement](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/statements/lock)
