using System.Globalization;
using System.Text;

namespace VL.DimensionReduction;

internal static class CsvFeatureParser
{
    public static FeatureSet Load(
        string filePath,
        FeatureColumnMode columnMode,
        string namedColumns,
        string excludeColumns,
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
        var excluded = ParseNameSet(excludeColumns);
        var dataRows = rows.Skip(dataStart).ToArray();
        var columns = ResolveColumns(headers, columnMode, namedColumns, labelIndex, excluded, dataRows);
        if (columns.Count == 0)
            throw new InvalidDataException("No feature columns selected from CSV.");

        var featureNames = BuildFeatureNames(columns, dataRows);
        if (featureNames.Count == 0)
            throw new InvalidDataException("No features could be built from the selected CSV columns.");

        featureNames = PruneFeatureNames(columns, dataRows, featureNames, FeatureMath.MaxFeatures);

        var sampleCount = dataRows.Length;
        var featureDimensions = featureNames.Count;
        var featureIndex = featureNames
            .Select((name, index) => (name, index))
            .ToDictionary(x => x.name, x => x.index, StringComparer.OrdinalIgnoreCase);

        var labels = new SpreadBuilder<string>(sampleCount);
        var matrix = new float[sampleCount][];

        for (var rowIndex = 0; rowIndex < dataRows.Length; rowIndex++)
        {
            var row = NormalizeRow(dataRows[rowIndex], columnCount);

            labels.Add(labelIndex >= 0 ? row[labelIndex] : $"row{rowIndex}");

            var rowFeatures = new float[featureDimensions];
            foreach (var column in columns)
            {
                var cell = row[column.Index];
                if (column.Kind == ColumnKind.Numeric)
                {
                    rowFeatures[featureIndex[column.Header]] = TextFeatureEncoder.ParseFloatOrZero(cell);
                    continue;
                }

                foreach (var token in TextFeatureEncoder.Tokenize(column.Header, cell))
                {
                    if (featureIndex.TryGetValue(token, out var idx))
                        rowFeatures[idx] += 1f;
                }
            }

            matrix[rowIndex] = rowFeatures;
        }

        var columnNames = new SpreadBuilder<string>(featureDimensions);
        foreach (var name in featureNames)
            columnNames.Add(name);

        return new FeatureSet(labels.ToSpread(), matrix, columnNames.ToSpread());
    }

    static List<string> PruneFeatureNames(List<ColumnSpec> columns, string[][] dataRows, List<string> featureNames, int maxFeatures)
    {
        if (featureNames.Count <= maxFeatures)
            return featureNames;

        var numericNames = new HashSet<string>(
            columns.Where(c => c.Kind == ColumnKind.Numeric).Select(c => c.Header),
            StringComparer.OrdinalIgnoreCase);

        var keptNumeric = featureNames.Where(n => numericNames.Contains(n)).ToList();
        var textNames = featureNames.Where(n => !numericNames.Contains(n)).ToList();
        var textBudget = Math.Max(0, maxFeatures - keptNumeric.Count);

        if (textBudget <= 0 || textNames.Count == 0)
            return keptNumeric.Take(maxFeatures).ToList();

        var textSet = textNames.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var frequencies = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var name in textNames)
            frequencies[name] = 0;

        foreach (var column in columns)
        {
            if (column.Kind != ColumnKind.Text)
                continue;

            foreach (var row in dataRows)
            {
                foreach (var token in TextFeatureEncoder.Tokenize(column.Header, row[column.Index]))
                {
                    if (textSet.Contains(token))
                        frequencies[token] = frequencies.GetValueOrDefault(token) + 1;
                }
            }
        }

        var topText = frequencies
            .OrderByDescending(kv => kv.Value)
            .ThenBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
            .Take(textBudget)
            .Select(kv => kv.Key)
            .ToList();

        var result = new List<string>(keptNumeric.Count + topText.Count);
        result.AddRange(keptNumeric);
        result.AddRange(topText);
        result.Sort(StringComparer.OrdinalIgnoreCase);
        return result;
    }

    static List<string> BuildFeatureNames(List<ColumnSpec> columns, string[][] dataRows)
    {
        var names = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var column in columns)
        {
            if (column.Kind == ColumnKind.Numeric)
            {
                if (seen.Add(column.Header))
                    names.Add(column.Header);
                continue;
            }

            foreach (var row in dataRows)
            {
                var cell = row[column.Index];
                foreach (var token in TextFeatureEncoder.Tokenize(column.Header, cell))
                {
                    if (seen.Add(token))
                        names.Add(token);
                }
            }
        }

        names.Sort(StringComparer.OrdinalIgnoreCase);
        return names;
    }

    static List<ColumnSpec> ResolveColumns(
        string[] headers,
        FeatureColumnMode mode,
        string namedColumns,
        int labelIndex,
        HashSet<string> excluded,
        string[][] dataRows)
    {
        var indices = mode switch
        {
            FeatureColumnMode.NamedColumns => ResolveNamedColumnIndices(headers, namedColumns),
            FeatureColumnMode.AutoNumeric => ResolveAutoNumericIndices(headers, labelIndex),
            _ => ResolveAutoAllIndices(headers, labelIndex, excluded),
        };

        var columns = new List<ColumnSpec>(indices.Count);
        foreach (var index in indices)
        {
            var header = headers[index];
            var cells = dataRows.Select(row => row[index]);
            var kind = mode == FeatureColumnMode.AutoNumeric
                ? ColumnKind.Numeric
                : TextFeatureEncoder.InferKind(header, cells);
            columns.Add(new ColumnSpec(index, header, kind));
        }

        return columns;
    }

    static int ResolveLabelIndex(string[] headers, string labelColumn)
    {
        if (string.IsNullOrWhiteSpace(labelColumn))
            return FindDefaultLabelIndex(headers);

        for (var i = 0; i < headers.Length; i++)
        {
            if (string.Equals(headers[i], labelColumn, StringComparison.OrdinalIgnoreCase))
                return i;
        }

        throw new InvalidDataException($"Label column '{labelColumn}' not found in CSV header.");
    }

    static int FindDefaultLabelIndex(string[] headers)
    {
        for (var i = 0; i < headers.Length; i++)
        {
            if (headers[i].Equals("Name", StringComparison.OrdinalIgnoreCase))
                return i;
        }

        return headers.Length > 1 ? 1 : 0;
    }

    static HashSet<string> ParseNameSet(string names)
    {
        if (string.IsNullOrWhiteSpace(names))
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        return names
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    static List<int> ResolveAutoAllIndices(string[] headers, int labelIndex, HashSet<string> excluded)
    {
        var indices = new List<int>();
        for (var i = 0; i < headers.Length; i++)
        {
            if (i == labelIndex)
                continue;

            if (excluded.Contains(headers[i]))
                continue;

            indices.Add(i);
        }

        return indices;
    }

    static List<int> ResolveAutoNumericIndices(string[] headers, int labelIndex)
    {
        var indices = new List<int>();
        for (var i = 0; i < headers.Length; i++)
        {
            if (i == labelIndex)
                continue;

            if (IsLikelyTextColumn(headers[i]))
                continue;

            indices.Add(i);
        }

        return indices;
    }

    static List<int> ResolveNamedColumnIndices(string[] headers, string namedColumns)
    {
        if (string.IsNullOrWhiteSpace(namedColumns))
            throw new InvalidDataException("NamedColumns mode requires a semicolon-separated column list.");

        var wanted = ParseNameSet(namedColumns);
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

    static string[] NormalizeRow(string[] row, int columnCount)
    {
        if (row.Length == columnCount)
            return row;

        var normalized = new string[columnCount];
        var copyCount = Math.Min(row.Length, columnCount);
        Array.Copy(row, normalized, copyCount);
        return normalized;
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
