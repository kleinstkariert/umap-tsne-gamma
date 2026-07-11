using VL.DimensionReduction;

var csv = args.Length > 0
    ? args[0]
    : Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "..",
        "data", "custom", "forbes_billionaires_JOINED_connections_industries_full.csv");

csv = Path.GetFullPath(csv);
Console.WriteLine($"Loading: {csv}");

try
{
    var set = CsvFeatureParser.Load(csv, FeatureColumnMode.AutoAll, "", "x;y;z;ID", "Name", ',', true);
    Console.WriteLine($"OK: rows={set.SampleCount}, features={set.FeatureDimensions}");
}
catch (Exception ex)
{
    Console.WriteLine($"FAIL: {ex.Message}");
    Environment.Exit(1);
}
