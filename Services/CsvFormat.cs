#nullable enable

using System.Text;

namespace DemoCrm.Services;

/// <summary>
/// Small, dependency-free CSV helpers shared by the export endpoints and the
/// import service. Fields follow RFC 4180 quoting rules.
/// </summary>
public static class CsvFormat
{
    /// <summary>
    /// Quotes a field when it contains a comma, a quote or a line break.
    /// Embedded quotes are doubled.
    /// </summary>
    public static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) < 0)
        {
            return value;
        }

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    /// <summary>
    /// Reads every CSV record from the reader. Supports quoted commas, escaped
    /// quotes (<c>""</c>), quoted line breaks and both CRLF and LF terminators.
    /// </summary>
    public static IReadOnlyList<string[]> Parse(TextReader reader)
    {
        var records = new List<string[]>();
        var row = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;

        while (true)
        {
            var current = reader.Read();
            if (current < 0)
            {
                if (field.Length > 0 || row.Count > 0)
                {
                    row.Add(field.ToString());
                    records.Add(row.ToArray());
                }

                break;
            }

            var ch = (char)current;

            if (inQuotes)
            {
                if (ch == '"')
                {
                    if (reader.Peek() == '"')
                    {
                        reader.Read();
                        field.Append('"');
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    field.Append(ch);
                }

                continue;
            }

            switch (ch)
            {
                case '"' when field.Length == 0:
                    inQuotes = true;
                    break;
                case ',':
                    row.Add(field.ToString());
                    field.Clear();
                    break;
                case '\r':
                    if (reader.Peek() == '\n')
                    {
                        reader.Read();
                    }

                    row.Add(field.ToString());
                    field.Clear();
                    records.Add(row.ToArray());
                    row.Clear();
                    break;
                case '\n':
                    row.Add(field.ToString());
                    field.Clear();
                    records.Add(row.ToArray());
                    row.Clear();
                    break;
                default:
                    field.Append(ch);
                    break;
            }
        }

        return records;
    }
}
