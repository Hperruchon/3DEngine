using System.Globalization;
using System.Text;
using Client.App.Ui;

namespace Client.App;

// ADR-0889: the one CSV writer of the app. A computer with the decimal comma has the semicolon between the cells.
internal static class CsvTable
{
    public static byte[] Bytes(IEnumerable<IReadOnlyList<string?>> rows)
    {
        var comma = CultureInfo.CurrentUICulture.NumberFormat.NumberDecimalSeparator == ",";
        var text = string.Concat(rows.Select(row => string.Join(comma ? ';' : ',', row.Select(Cell)) + "\r\n"));
        // The mark tells the table program that the letters are UTF-8.
        return [.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(text)];
    }

    public static string Number(double value) => WindowTexts.Number(value.ToString("0.###", CultureInfo.InvariantCulture));

    // A table program calculates a cell that starts with one of these signs, and a name can come from a file of another person.
    private static string Cell(string? value) => value is null ? "" : $"\"{(value.Length > 1 && "=+-@\t\r".Contains(value[0]) ? "'" : "")}{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
}
