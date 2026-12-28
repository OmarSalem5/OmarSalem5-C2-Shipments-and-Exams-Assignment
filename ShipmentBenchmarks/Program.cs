using System.Text;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;

BenchmarkRunner.Run<ShipmentListBenchmarks>();

[MemoryDiagnoser]
public class ShipmentListBenchmarks
{
    private const string SampleLine = "SH-1001 | Ahmed Mostafa | Berlin to Cairo | Delivered Late";

    [Params(10, 100, 1000)]
    public int LineCount { get; set; }

    [Benchmark(Baseline = true)]
    public string StringConcat()
    {
        string result = string.Empty;
        for (int i = 1; i <= LineCount; i++)
        {
            result += $"{i}. {SampleLine}\n";
        }
        return result;
    }

    [Benchmark]
    public string Builder()
    {
        StringBuilder sb = new StringBuilder();
        for (int i = 1; i <= LineCount; i++)
        {
            sb.Append(i).Append(". ").Append(SampleLine).Append('\n');
        }
        return sb.ToString();
    }

    [Benchmark]
    public string BuilderWithCapacity()
    {
        int estimatedLineLength = SampleLine.Length + 8;
        StringBuilder sb = new StringBuilder(LineCount * estimatedLineLength);
        for (int i = 1; i <= LineCount; i++)
        {
            sb.Append(i).Append(". ").Append(SampleLine).Append('\n');
        }
        return sb.ToString();
    }
}