using System.Text;

namespace VL.DimensionReduction;

internal static class CsvLineParser
{
    public static string[] SplitLine(string line, char delimiter)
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

    public static char ParseDelimiter(string separator)
    {
        if (string.IsNullOrEmpty(separator))
            return ',';

        return separator[0];
    }
}
