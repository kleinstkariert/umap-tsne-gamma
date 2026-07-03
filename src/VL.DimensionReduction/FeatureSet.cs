namespace VL.DimensionReduction;

public enum EmbeddingMethod
{
    PCA,
    TSNE,
    UMAP,
}

public enum FeatureColumnMode
{
    /// <summary>Use every column that parses as a number.</summary>
    AutoNumeric,
    /// <summary>Semicolon-separated header names (case-insensitive).</summary>
    NamedColumns,
}

public readonly struct FeatureSet
{
    public FeatureSet(Spread<string> labels, Spread<float> features, int sampleCount, int featureDimensions, Spread<string> columnNames)
    {
        Labels = labels;
        Features = features;
        SampleCount = sampleCount;
        FeatureDimensions = featureDimensions;
        ColumnNames = columnNames;
    }

    public Spread<string> Labels { get; }
    public Spread<float> Features { get; }
    public int SampleCount { get; }
    public int FeatureDimensions { get; }
    public Spread<string> ColumnNames { get; }

    public static FeatureSet Empty { get; } = new(
        Spread.Create<string>(),
        Spread.Create<float>(),
        0,
        0,
        Spread.Create<string>());
}
