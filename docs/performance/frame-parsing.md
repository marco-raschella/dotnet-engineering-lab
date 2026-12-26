# Parsing, spans and allocations

[.NET Engineering Lab](../../README.md)

Suppose a collector reads many short frames of the form `sequence|bytes`. The input is already a managed string. The [two parsers](../../src/EngineeringLab.Core/Performance/FrameParser.cs) accept the same ASCII decimal fields, reject overflow and clear output when parsing fails. Tests cover malformed input and the numeric boundary so the benchmark compares equivalent work.

## Mechanics and cost

The baseline splits the input into a string array and field strings on valid two-field inputs. The span version finds the first separator, then passes two views into the existing string to the same validation and integer parser. An extra separator remains in the second view and fails digit validation. The explicit digit check also enforces the frame contract when numeric parsing accepts trailing NULs.

The span overload borrows the source string for the duration of the call. It returns two integers, so no view needs to outlive the call. Both paths share digit validation and integer conversion. The benchmark isolates the cost of finding and representing the two fields.

## Measured results

BenchmarkDotNet 0.15.8, Release, `ShortRun` with one launch, three warmup iterations and three measurement iterations per case. The host was a Debian 13 cloud container on an AMD EPYC 9V74 (2.60 GHz), with three logical cores reported by the harness and a two-CPU cgroup quota. The run used .NET SDK 10.0.405, .NET runtime 10.0.16, x64 RyuJIT (x86-64-v4) and concurrent workstation GC. [Measured source revision](https://github.com/marco-raschella/dotnet-engineering-lab/commit/855a8d53383ac1a9fb524dd995e540c03f89c628)

| Shape | Input | Split mean ± SD | Span mean ± SD | Split bytes/op | Span bytes/op |
| --- | --- | ---: | ---: | ---: | ---: |
| Short | `42\|128` | 86.41 ± 4.89 ns | 27.13 ± 1.41 ns | 104 | 0 |
| Wide | `2147483647\|1073741824` | 105.30 ± 3.44 ns | 50.50 ± 1.80 ns | 136 | 0 |
| Invalid | `2147483647\|107374182x` | 73.08 ± 15.02 ns | 14.36 ± 1.38 ns | 136 | 0 |

Allocation figures are managed bytes per operation from `MemoryDiagnoser`. The split path allocated an array and two strings even when digit validation rejected the frame. The span path recorded zero managed allocations for all three inputs and had a lower mean in each comparison. The 99.9% timing intervals were wide with three iterations, especially for the invalid split case. Treat the timings as an observation from this host and workload. The run reused one input per case and did not measure ingestion, GC behavior under load or service latency.

## Reproduce the benchmark

From the repository root with the .NET 10 SDK, run:

```bash
dotnet restore EngineeringLab.slnx --locked-mode
dotnet run -c Release --no-restore --project benchmarks/EngineeringLab.Benchmarks -- \
  --filter '*FrameParsingBenchmarks*' --job Short
```

[Benchmark setup](../../benchmarks/EngineeringLab.Benchmarks/Program.cs) prepares the input before measurement. Each operation calls one parser and returns its success flag and fields. BenchmarkDotNet writes its report under `BenchmarkDotNet.Artifacts/results`. For tighter timing estimates, omit `--job Short` on a quiet machine. Run `dotnet run --project src/EngineeringLab.Demos -- parsing` to see the parser outputs without running a benchmark.

## Trade-offs and limitations

Splitting is a readable baseline for cold paths. Span slicing is worth measuring when parsing or allocation accounts for a meaningful share of total cost. Parsing UTF-8 directly would move the benchmark boundary and require a matching baseline.

Pooling offers little here because the string already owns the input and the parser returns only integers. A pooled buffer passed across an asynchronous boundary needs an ownership transfer or a copy before the buffer is returned.

[GC fundamentals](https://learn.microsoft.com/en-us/dotnet/standard/garbage-collection/fundamentals) · [Span and memory guidelines](https://learn.microsoft.com/en-us/dotnet/standard/memory-and-spans/memory-t-usage-guidelines) · [.NET 10 ReadOnlySpan source](https://github.com/dotnet/runtime/blob/v10.0.0/src/libraries/System.Private.CoreLib/src/System/ReadOnlySpan.cs) · [BenchmarkDotNet diagnosers](https://benchmarkdotnet.org/Configs/Diagnosers.htm)
