namespace VL.DimensionReduction;

public enum FeatureColumnMode
{
    /// <summary>All columns except label/excluded: numbers as values, text as token features.</summary>
    AutoAll,
    /// <summary>Only columns that parse as numbers (legacy behaviour).</summary>
    AutoNumeric,
    /// <summary>Semicolon-separated header names (case-insensitive).</summary>
    NamedColumns,
}
