namespace VL.DimensionReduction;

/// <summary>In-memory feature table passed by reference between loader and reducer (avoids huge Spread wires).</summary>
public sealed class FeatureMatrix
{
    internal readonly float[][] Data;

    internal FeatureMatrix(float[][] data) => Data = data ?? Array.Empty<float[]>();

    public int RowCount => Data.Length;

    public int ColumnCount => Data.Length > 0 ? Data[0].Length : 0;

    public bool IsValid => RowCount > 0 && ColumnCount > 0;

    public static FeatureMatrix Empty { get; } = new(Array.Empty<float[]>());
}
