# Bounded work with channels

[Asynchrony and concurrency](README.md) · [Engineering Lab](../../README.md)

An import pipeline must process a stream of items while staying within its downstream concurrency budget. Starting one asynchronous operation per item and then calling `Task.WhenAll` can retain large numbers of tasks, payloads and pending I/O operations. A worker pool fixes active concurrency. A bounded channel adds a limit on buffered work.

## Mechanics and ownership

[BoundedWork](../../src/EngineeringLab.Core/Concurrency/BoundedWork.cs) creates one producer and a fixed number of consumers. `BoundedChannelFullMode.Wait` makes the producer wait asynchronously when the buffer fills. At steady saturation with a lazy input sequence, there can be up to `workers` items inside handlers, `capacity` buffered items and one item waiting to be written. The sequence can still own additional storage, and handlers can retain or enqueue their own items.

The producer owns channel completion. Each worker awaits its handler. A failure cancels sibling operations and the producer, which releases a producer waiting to write. The outer task awaits the group and observes failure. Cancellation is cooperative, so a handler or enumerator that blocks and ignores cancellation can delay shutdown. Buffered work may remain after failure. Handler starts and finishes can occur in different orders even when channel reads are FIFO.

`Channel<T>` exposes completion and asynchronous read/write contracts. The bounded channel in .NET 10 tracks waiting readers and writers internally. Treat queue layout and wake-up mechanics as implementation details. The overload policy is the API behavior to design around.

## Run the lab

```bash
dotnet run --project src/EngineeringLab.Demos -- channels
dotnet test tests/EngineeringLab.UnitTests --filter FullyQualifiedName~BoundedWorkTests
```

[The tests](../../tests/EngineeringLab.UnitTests/BoundedWorkTests.cs) use gates for saturation, then simulate producer failure, handler failure and cancellation. The delay in the console demo stands in for asynchronous I/O.

## Trade-offs and interview discussion

**Would a semaphore around the callback solve the same problem?** It bounds active callbacks. If the code creates one task per item up front, the tasks waiting for the semaphore still scale with input size. `Parallel.ForEachAsync` can be a simpler choice for a single bounded processing stage. An explicit channel is useful when producer backpressure, independent capacity or drop behavior is part of the design.

**How do we size the channel?** Start from the downstream concurrency limit, a memory budget and acceptable queue age. Track saturation time, queue age and end-to-end latency under bursts. Larger buffers absorb bursts and can also turn load spikes into stale work. Dropping may fit telemetry when loss is acceptable. Commands accepted for later execution often need durable storage and clear admission semantics.

**What happens when a handler commits a side effect and then throws?** Cancellation ends sibling work when they observe it. The external side effect remains. Restarting the input from a checkpoint needs replay-safe side effects or a durable acknowledgement strategy. See [reliable jobs](../system-design/jobs.md).

[Channels](https://learn.microsoft.com/en-us/dotnet/core/extensions/channels) · [.NET 10 BoundedChannel source](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Threading.Channels/src/System/Threading/Channels/BoundedChannel.cs)
