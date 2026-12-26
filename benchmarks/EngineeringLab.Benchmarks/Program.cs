using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using EngineeringLab.Core.Performance;

BenchmarkSwitcher.FromAssembly(typeof(FrameParsingBenchmarks).Assembly).Run(args);

[MemoryDiagnoser]
public class FrameParsingBenchmarks
{
    private string _frame = null!;

    [Params("short", "wide", "invalid")]
    public string Shape { get; set; } = null!;

    [GlobalSetup]
    public void Setup()
    {
        _frame = Shape switch
        {
            "short" => "42|128",
            "wide" => "2147483647|1073741824",
            "invalid" => "2147483647|107374182x",
            _ => throw new InvalidOperationException($"Unknown frame shape {Shape}.")
        };
    }

    [Benchmark(Baseline = true)]
    public (bool Success, int Sequence, int Bytes) Split()
    {
        bool success = FrameParser.TryParseSplit(_frame, out var result);
        return (success, result.Sequence, result.Bytes);
    }

    [Benchmark]
    public (bool Success, int Sequence, int Bytes) Span()
    {
        bool success = FrameParser.TryParseSpan(_frame, out var result);
        return (success, result.Sequence, result.Bytes);
    }
}
