using System.Text;

namespace VL.DimensionReduction;

internal sealed class CsvTable
{
    public static CsvTable Empty { get; } = new(
        Spread.Create<Spread<string>>(),
        Spread.Create<string>(),
        0,
        0);

    CsvTable(Spread<Spread<string>> rows, Spread<string> header, int rowCount, int columnCount)
    {
        Rows = rows;
        Header = header;
        RowCount = rowCount;
        ColumnCount = columnCount;
    }

    public Spread<Spread<string>> Rows { get; }
    public Spread<string> Header { get; }
    public int RowCount { get; }
    public int ColumnCount { get; }

    public static CsvTable Load(string filePath, char delimiter, bool hasHeader)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            throw new FileNotFoundException("CSV file not found.", filePath);

        var lines = File.ReadAllLines(filePath, Encoding.UTF8);
        var parsedRows = new List<string[]>(lines.Length);
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;
            parsedRows.Add(CsvLineParser.SplitLine(line, delimiter));
        }

        if (parsedRows.Count == 0)
            return Empty;

        var columnCount = parsedRows.Max(row => row.Length);
        var normalizedRows = parsedRows
            .Select(row => NormalizeRow(row, columnCount))
            .ToArray();

        Spread<string> header = Spread.Create<string>();
        if (hasHeader && normalizedRows.Length > 0)
            header = ToSpread(normalizedRows[0]);

        return new CsvTable(ToRowSpread(normalizedRows), header, normalizedRows.Length, columnCount);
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

    static Spread<string> ToSpread(string[] cells)
    {
        var builder = new SpreadBuilder<string>(cells.Length);
        foreach (var cell in cells)
            builder.Add(cell);
        return builder.ToSpread();
    }

    static Spread<Spread<string>> ToRowSpread(string[][] rows)
    {
        var builder = new SpreadBuilder<Spread<string>>(rows.Length);
        foreach (var row in rows)
            builder.Add(ToSpread(row));
        return builder.ToSpread();
    }
}
