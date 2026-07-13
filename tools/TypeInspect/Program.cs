using System.Diagnostics;
using VL.DimensionReduction;

var csv = args.Length > 0
    ? args[0]
    : Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "..",
        "data", "custom", "forbes_billionaires_JOINED_connections_industries_full.csv");

csv = Path.GetFullPath(csv);
var method = args.Length > 1 && Enum.TryParse<EmbeddingMethod>(args[1], true, out var m) ? m : EmbeddingMethod.PCA;

Console.WriteLine($"Loading: {csv}");
var set = CsvFeatureParser.Load(csv, FeatureColumnMode.AutoAll, "", "ID", "ID", ',', true, FeatureMath.DefaultMaxFeatures);
Console.WriteLine($"Loaded: rows={set.SampleCount}, features={set.FeatureDimensions}");

var matrix = new FeatureMatrix(set.Matrix);
var sw = Stopwatch.StartNew();
if (!EmbeddingEngine.TryCompute(
        out var embedding,
        out var error,
        matrix,
        method,
        3,
        standardize: true,
        normalizeOutput: true,
        seed: 42,
        perplexity: 30f,
        maxIterations: 500,
        neighbors: 15,
        minDist: 0.1f,
        compute: true))
{
    Console.WriteLine($"EMBED FAIL ({sw.Elapsed}): {error}");
    Environment.Exit(1);
}

Console.WriteLine($"EMBED OK ({method}, {sw.Elapsed}): {embedding.Length} points, status={error}");
