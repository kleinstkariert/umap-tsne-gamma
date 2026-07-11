using System.Globalization;
using System.Text;

namespace VL.DimensionReduction;

internal enum ColumnKind
{
    Numeric,
    Text,
}

internal readonly struct ColumnSpec
{
    public ColumnSpec(int index, string header, ColumnKind kind)
    {
        Index = index;
        Header = header;
        Kind = kind;
    }

    public int Index { get; }
    public string Header { get; }
    public ColumnKind Kind { get; }
}

internal static class TextFeatureEncoder
{
    static readonly char[] TokenSeparators = ['/', ',', ';', '|', '\n', '\r', '\t'];

    public static IEnumerable<string> Tokenize(string columnHeader, string cell)
    {
        if (string.IsNullOrWhiteSpace(cell))
            yield break;

        var trimmed = cell.Trim();
        var parts = trimmed.Split(TokenSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length <= 1)
        {
            yield return $"{columnHeader}:{trimmed.ToLowerInvariant()}";
            yield break;
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var part in parts)
        {
            if (part.Length == 0)
                continue;

            var token = $"{columnHeader}:{part.ToLowerInvariant()}";
            if (seen.Add(token))
                yield return token;
        }
    }

    public static float ParseFloatOrZero(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return 0f;

        return TryParseFloat(text, out var value) ? value : 0f;
    }

    public static bool TryParseFloat(string text, out float value)
    {
        text = text.Trim();
        if (text.Length == 0)
        {
            value = 0f;
            return false;
        }

        return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            || float.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value);
    }

    public static ColumnKind InferKind(string header, IEnumerable<string> cells)
    {
        var nonEmpty = 0;
        var numeric = 0;
        foreach (var cell in cells)
        {
            if (string.IsNullOrWhiteSpace(cell))
                continue;

            nonEmpty++;
            if (TryParseFloat(cell, out _))
                numeric++;
        }

        if (nonEmpty == 0)
            return ColumnKind.Text;

        return numeric == nonEmpty ? ColumnKind.Numeric : ColumnKind.Text;
    }
}
