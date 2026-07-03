using System.Globalization;
using System.Text;

namespace VL.DimensionReduction;

internal static class CsvFeatureParser
{
    public static FeatureSet Load(
        string filePath,
        FeatureColumnMode columnMode,
        string namedColumns,
        string labelColumn,
        char delimiter,
        bool hasHeader)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            throw new FileNotFoundException("CSV file not found.", filePath);

        var lines = File.ReadAllLines(filePath, Encoding.UTF8);
        if (lines.Length == 0)
            return FeatureSet.Empty;

        var rows = new List<string[]>(lines.Length);
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;
            rows.Add(SplitCsvLine(line, delimiter));
        }

        if (rows.Count == 0)
            return FeatureSet.Empty;

        var header = hasHeader ? rows[0] : null;
        var dataStart = hasHeader ? 1 : 0;
        if (dataStart >= rows.Count)
            return FeatureSet.Empty;

        var columnCount = rows[dataStart].Length;
        var headers = header ?? Enumerable.Range(0, columnCount).Select(i => $"col{i}").ToArray();
        if (headers.Length != columnCount)
            throw new InvalidDataException("CSV header column count does not match data rows.");

        var labelIndex = ResolveLabelIndex(headers, labelColumn);
        var featureIndices = ResolveFeatureIndices(headers, columnMode, namedColumns, labelIndex);
        if (featureIndices.Count == 0)
            throw new InvalidDataException("No numeric feature columns found in CSV.");

        var sampleCount = rows.Count - dataStart;
        var featureDimensions = featureIndices.Count;
        var labels = new SpreadBuilder<string>(sampleCount);
        var features = new SpreadBuilder<float>(sampleCount * featureDimensions);
        var columnNames = new SpreadBuilder<string>(featureDimensions);

        foreach (var idx in featureIndices)
            columnNames.Add(headers[idx]);

        for (var rowIndex = dataStart; rowIndex < rows.Count; rowIndex++)
        {
            var row = rows[rowIndex];
            if (row.Length != columnCount)
                throw new InvalidDataException($"Row {rowIndex + 1} has {row.Length} columns, expected {columnCount}.");

            labels.Add(labelIndex >= 0 ? row[labelIndex] : $"row{rowIndex - dataStart}");

            foreach (var idx in featureIndices)
            {
                if (!TryParseFloat(row[idx], out var value))
                    throw new InvalidDataException($"Non-numeric value '{row[idx]}' in column '{headers[idx]}' at row {rowIndex + 1}.");
                features.Add(value);
            }
        }

        return new FeatureSet(labels.ToSpread(), features.ToSpread(), sampleCount, featureDimensions, columnNames.ToSpread());
    }

    static int ResolveLabelIndex(string[] headers, string labelColumn)
    {
        if (string.IsNullOrWhiteSpace(labelColumn))
            return headers.Length > 1 ? 1 : 0;

        for (var i = 0; i < headers.Length; i++)
        {
            if (string.Equals(headers[i], labelColumn, StringComparison.OrdinalIgnoreCase))
                return i;
        }

        throw new InvalidDataException($"Label column '{labelColumn}' not found in CSV header.");
    }

    static List<int> ResolveFeatureIndices(string[] headers, FeatureColumnMode mode, string namedColumns, int labelIndex)
    {
        return mode switch
        {
            FeatureColumnMode.NamedColumns => ResolveNamedColumns(headers, namedColumns),
            _ => ResolveAutoNumeric(headers, labelIndex),
        };
    }

    static List<int> ResolveAutoNumeric(string[] headers, int labelIndex)
    {
        var indices = new List<int>();
        for (var i = 0; i < headers.Length; i++)
        {
            if (i == labelIndex)
                continue;

            var name = headers[i];
            if (IsLikelyTextColumn(name))
                continue;

            indices.Add(i);
        }

        return indices;
    }

    static List<int> ResolveNamedColumns(string[] headers, string namedColumns)
    {
        if (string.IsNullOrWhiteSpace(namedColumns))
            throw new InvalidDataException("NamedColumns mode requires a semicolon-separated column list.");

        var wanted = namedColumns
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var indices = new List<int>();
        for (var i = 0; i < headers.Length; i++)
        {
            if (wanted.Contains(headers[i]))
                indices.Add(i);
        }

        if (indices.Count == 0)
            throw new InvalidDataException("None of the requested feature columns were found in the CSV header.");

        return indices;
    }

    static bool IsLikelyTextColumn(string header)
    {
        return header.Equals("Name", StringComparison.OrdinalIgnoreCase)
            || header.Equals("ID", StringComparison.OrdinalIgnoreCase)
            || header.Equals("x", StringComparison.OrdinalIgnoreCase)
            || header.Equals("y", StringComparison.OrdinalIgnoreCase)
            || header.Equals("z", StringComparison.OrdinalIgnoreCase)
            || header.Contains("industr", StringComparison.OrdinalIgnoreCase)
            || header.Contains("connection", StringComparison.OrdinalIgnoreCase)
            || header.Contains("url", StringComparison.OrdinalIgnoreCase)
            || header.Contains("country", StringComparison.OrdinalIgnoreCase)
            || header.Contains("residence", StringComparison.OrdinalIgnoreCase);
    }

    static bool TryParseFloat(string text, out float value)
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

    static string[] SplitCsvLine(string line, char delimiter)
    {
        var cells = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }

                continue;
            }

            if (c == delimiter && !inQuotes)
            {
                cells.Add(current.ToString());
                current.Clear();
                continue;
            }

            current.Append(c);
        }

        cells.Add(current.ToString());
        return cells.ToArray();
    }
}
