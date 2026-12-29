namespace Smart.Text.Japanese.Benchmark;

using System.Text.RegularExpressions;

using BenchmarkDotNet.Attributes;

[Config(typeof(BenchmarkConfig))]
public partial class KanaCharacterBenchmark
{
    private const int N = 1000;

    private string katakana = default!;
    private string hiragana = default!;

    [ParamsSource(nameof(Lengths))]
    public int Length { get; set; }

    public static IEnumerable<int> Lengths => [3, 20];

    [GlobalSetup]
    public void Setup()
    {
        katakana = "ジョンソンエンドジョンソンコーポレーション"[..Length];
        hiragana = "らーめんとちゃーはんとぎょうざをくださいな"[..Length];
    }

    [GeneratedRegex("^[ァ-ヶー]*$", RegexOptions.CultureInvariant)]
    private static partial Regex KatakanaRegex();

    [Benchmark(OperationsPerInvoke = N)]
    public int IsKatakana()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += KanaCharacter.IsKatakana(katakana) ? 1 : 0;
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public int IsKatakanaExtended()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += KanaCharacter.IsKatakana(katakana, extended: true) ? 1 : 0;
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public int IsKatakanaRegex()
    {
        var regex = KatakanaRegex();
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += regex.IsMatch(katakana) ? 1 : 0;
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public int IsHiragana()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += KanaCharacter.IsHiragana(hiragana) ? 1 : 0;
        }

        return total;
    }

    [Benchmark(OperationsPerInvoke = N)]
    public int ContainsHalfWidthKana()
    {
        var total = 0;
        for (var i = 0; i < N; i++)
        {
            total += KanaCharacter.ContainsHalfWidthKana(hiragana) ? 1 : 0;
        }

        return total;
    }
}
