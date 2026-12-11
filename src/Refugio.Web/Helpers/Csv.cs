using System.Text;

namespace Refugio.Web.Helpers;

/// <summary>Shared CSV writing for the export endpoints.</summary>
public static class Csv
{
    public static string Field(object? value)
    {
        var s = value?.ToString() ?? "";
        // Prefix formula-injection chars so spreadsheets don't execute them.
        if (s.Length > 0 && s[0] is '=' or '+' or '-' or '@' or '\t' or '\r')
            s = "'" + s;
        return s.Contains(',') || s.Contains('"') || s.Contains('\n')
            ? $"\"{s.Replace("\"", "\"\"")}\""
            : s;
    }

    public static byte[] Bytes(IEnumerable<string> rows)
        => Encoding.UTF8.GetBytes(string.Join("\r\n", rows));
}
