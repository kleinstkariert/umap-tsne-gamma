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

    internal FeatureMatrix Clone()
    {
        if (!IsValid)
            return Empty;

        var copy = new float[RowCount][];
        for (var i = 0; i < RowCount; i++)
        {
            copy[i] = new float[ColumnCount];
            Array.Copy(Data[i], copy[i], ColumnCount);
        }

        return new FeatureMatrix(copy);
    }
}
