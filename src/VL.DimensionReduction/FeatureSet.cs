namespace VL.DimensionReduction;

public enum EmbeddingMethod
{
    PCA,
    TSNE,
    UMAP,
}

public readonly struct FeatureSet
{
    public FeatureSet(Spread<string> labels, float[][] matrix, Spread<string> columnNames)
    {
        Labels = labels;
        Matrix = matrix;
        ColumnNames = columnNames;
    }

    public Spread<string> Labels { get; }
    public float[][] Matrix { get; }
    public Spread<string> ColumnNames { get; }

    public int SampleCount => Matrix.Length;
    public int FeatureDimensions => Matrix.Length > 0 ? Matrix[0].Length : 0;

    public static FeatureSet Empty { get; } = new(
        Spread.Create<string>(),
        Array.Empty<float[]>(),
        Spread.Create<string>());
}
