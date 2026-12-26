# Parsing, spans and allocations

[.NET Engineering Lab](../../README.md)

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

## Trade-offs and limitations

Splitting is a readable baseline for cold paths. Span slicing is worth measuring when parsing or allocation accounts for a meaningful share of total cost. Parsing UTF-8 directly would move the benchmark boundary and require a matching baseline.

Pooling offers little here because the string already owns the input and the parser returns only integers. A pooled buffer passed across an asynchronous boundary needs an ownership transfer or a copy before the buffer is returned.

[GC fundamentals](https://learn.microsoft.com/en-us/dotnet/standard/garbage-collection/fundamentals) · [Span and memory guidelines](https://learn.microsoft.com/en-us/dotnet/standard/memory-and-spans/memory-t-usage-guidelines) · [.NET 10 ReadOnlySpan source](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Private.CoreLib/src/System/ReadOnlySpan.cs) · [BenchmarkDotNet diagnosers](https://benchmarkdotnet.org/Configs/Diagnosers.htm)
