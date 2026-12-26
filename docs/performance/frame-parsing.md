# Parsing, spans and allocations

[CLR, memory and performance](README.md) · [Engineering Lab](../../README.md)

Suppose a collector reads many short frames of the form `sequence|bytes`. The input is already a managed string. The [two parsers](../../src/EngineeringLab.Core/Performance/FrameParser.cs) accept the same ASCII decimal fields, reject overflow and clear output when parsing fails. Tests cover malformed input and the numeric boundary so the benchmark compares equivalent work.

## Mechanics and cost

The baseline splits the input into a string array and field strings on valid two-field inputs. The span version finds the first separator, then passes two views into the existing string to the same validation and integer parser. An extra separator remains in the second view and fails digit validation. The explicit digit check also enforces the frame contract when numeric parsing accepts trailing NULs.

A span is a byref-like view with a length. Its backing storage can be managed, stack-allocated or unmanaged. In the .NET 10 runtime implementation, slicing constructs an adjusted reference and length without copying elements. Ref safety is a C# rule. C# 13 and later permit some uses of spans in async methods when their lifetimes stay outside suspension points. Use `ReadOnlyMemory<T>` and an explicit ownership policy when a buffer must survive an await or be retained.

Managed allocation is often inexpensive at the point of allocation. A sustained allocation rate can increase collection frequency. Survivor lifetimes, large buffers and GC mode also matter. Measure request throughput, allocation rate and tail latency before deciding whether a microbenchmark result applies to a service.

## Run the lab

```bash
dotnet run --project src/EngineeringLab.Demos -- parsing
dotnet run -c Release --project benchmarks/EngineeringLab.Benchmarks -- --filter '*FrameParsingBenchmarks*'
```

[The benchmark](../../benchmarks/EngineeringLab.Benchmarks/Program.cs) supplies short, wide and invalid frames with input setup outside the measurement. Compare allocations and elapsed time for each pair and record the runtime and platform if you publish numbers. Add `--job Dry` for a harness check.

## Trade-offs and interview discussion

**Why keep the split implementation?** It is a clear baseline for small inputs or cold paths. Span slicing pays off when fields can be consumed as views and a meaningful share of total cost is parsing or allocation. A UTF-8 protocol might benefit from parsing bytes directly, which changes the benchmark boundary and needs a new baseline.

**A pooled buffer is passed through an async queue. Why can the consumer read the next request's bytes?** A memory view and an ownership lease are separate. Returning the array to the pool lets the next renter overwrite it. Transfer ownership explicitly or copy the payload before returning the buffer.

**Would adding `ArrayPool<T>` help this span parser?** The string already owns the storage and the parser retains no view after returning. Pooling adds a lease and cleanup obligations without providing a needed buffer in this case.

[GC fundamentals](https://learn.microsoft.com/en-us/dotnet/standard/garbage-collection/fundamentals) · [Span and memory guidelines](https://learn.microsoft.com/en-us/dotnet/standard/memory-and-spans/memory-t-usage-guidelines) · [.NET 10 ReadOnlySpan source](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Private.CoreLib/src/System/ReadOnlySpan.cs) · [BenchmarkDotNet diagnosers](https://benchmarkdotnet.org/Configs/Diagnosers.htm)
