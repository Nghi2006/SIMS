using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace SIMS.Persistence.CsvStorage;

public static class CsvFileHelper
{
    // Lock per file path to prevent conflicts during concurrent read/write operations
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> FileLocks = new();

    private static SemaphoreSlim GetLock(string filePath) =>
        FileLocks.GetOrAdd(Path.GetFullPath(filePath), _ => new SemaphoreSlim(1, 1));

    // Retrieve only scalar properties (excluding navigation properties such as Department, User, ICollection, etc.)
    public static PropertyInfo[] GetScalarProperties(Type type)
    {
        return type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead && p.CanWrite && IsScalarType(p.PropertyType))
            .ToArray();
    }

    private static bool IsScalarType(Type type)
    {
        var underlying = Nullable.GetUnderlyingType(type) ?? type;
        return underlying.IsPrimitive
               || underlying.IsEnum
               || underlying == typeof(string)
               || underlying == typeof(Guid)
               || underlying == typeof(DateTime)
               || underlying == typeof(DateTimeOffset)
               || underlying == typeof(decimal);
    }

    // ===== Read all records from a CSV file =====
    public static async Task<List<T>> ReadAllAsync<T>(string filePath) where T : class, new()
    {
        var semaphore = GetLock(filePath);
        await semaphore.WaitAsync();
        try
        {
            if (!File.Exists(filePath))
                return new List<T>();

            var content = await File.ReadAllTextAsync(filePath, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(content))
                return new List<T>();

            var rows = ParseCsv(content);
            if (rows.Count <= 1) // Header row only or empty
                return new List<T>();

            var headers = rows[0];
            var props = GetScalarProperties(typeof(T))
                .ToDictionary(p => p.Name, p => p, StringComparer.OrdinalIgnoreCase);

            var result = new List<T>(rows.Count - 1);
            for (int i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.Count == 1 && string.IsNullOrWhiteSpace(row[0]))
                    continue;

                var item = new T();
                for (int col = 0; col < headers.Count && col < row.Count; col++)
                {
                    if (props.TryGetValue(headers[col], out var prop))
                    {
                        var converted = ConvertFromString(row[col], prop.PropertyType);
                        prop.SetValue(item, converted);
                    }
                }
                result.Add(item);
            }

            return result;
        }
        finally
        {
            semaphore.Release();
        }
    }

    // ===== Write the entire collection to a CSV file =====
    public static async Task WriteAllAsync<T>(string filePath, IEnumerable<T> items) where T : class
    {
        var semaphore = GetLock(filePath);
        await semaphore.WaitAsync();
        try
        {
            var dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var props = GetScalarProperties(typeof(T));
            var sb = new StringBuilder();

            // Column header row
            sb.AppendLine(string.Join(",", props.Select(p => EscapeField(p.Name))));

            // Data rows
            foreach (var item in items)
            {
                var values = props.Select(p => EscapeField(ConvertToString(p.GetValue(item))));
                sb.AppendLine(string.Join(",", values));
            }

            // Use UTF-8 with BOM so Excel opens accented characters properly without encoding issues
            var utf8WithBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
            await File.WriteAllTextAsync(filePath, sb.ToString(), utf8WithBom);
        }
        finally
        {
            semaphore.Release();
        }
    }

    // ===== CSV Formatting & Parsing (RFC 4180) =====
    private static string EscapeField(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }
        return value;
    }

    private static List<List<string>> ParseCsv(string content)
    {
        var rows = new List<List<string>>();
        var currentRow = new List<string>();
        var field = new StringBuilder();
        bool inQuotes = false;

        // Strip BOM character if present
        if (content.Length > 0 && content[0] == '\uFEFF')
            content = content[1..];

        for (int i = 0; i < content.Length; i++)
        {
            char c = content[i];

            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < content.Length && content[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    field.Append(c);
                }
            }
            else
            {
                if (c == '"')
                {
                    inQuotes = true;
                }
                else if (c == ',')
                {
                    currentRow.Add(field.ToString());
                    field.Clear();
                }
                else if (c == '\r')
                {
                    if (i + 1 < content.Length && content[i + 1] == '\n')
                        i++;

                    currentRow.Add(field.ToString());
                    field.Clear();
                    rows.Add(currentRow);
                    currentRow = new List<string>();
                }
                else if (c == '\n')
                {
                    currentRow.Add(field.ToString());
                    field.Clear();
                    rows.Add(currentRow);
                    currentRow = new List<string>();
                }
                else
                {
                    field.Append(c);
                }
            }
        }

        if (field.Length > 0 || currentRow.Count > 0)
        {
            currentRow.Add(field.ToString());
            rows.Add(currentRow);
        }

        return rows;
    }

    private static string ConvertToString(object? value)
    {
        if (value == null) return string.Empty;

        return value switch
        {
            DateTime dt => dt.ToString("O", CultureInfo.InvariantCulture),
            DateTimeOffset dto => dto.ToString("O", CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? string.Empty
        };
    }

    private static object? ConvertFromString(string raw, Type targetType)
    {
        var underlying = Nullable.GetUnderlyingType(targetType);
        bool isNullable = underlying != null;
        var type = underlying ?? targetType;

        if (string.IsNullOrEmpty(raw))
        {
            if (type == typeof(string)) return string.Empty;
            return isNullable ? null : Activator.CreateInstance(type);
        }

        if (type == typeof(string)) return raw;
        if (type == typeof(Guid)) return Guid.Parse(raw);
        if (type == typeof(int)) return int.Parse(raw, CultureInfo.InvariantCulture);
        if (type == typeof(long)) return long.Parse(raw, CultureInfo.InvariantCulture);
        if (type == typeof(double)) return double.Parse(raw, CultureInfo.InvariantCulture);
        if (type == typeof(decimal)) return decimal.Parse(raw, CultureInfo.InvariantCulture);
        if (type == typeof(bool)) return bool.Parse(raw);
        if (type == typeof(DateTime))
            return DateTime.Parse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        if (type == typeof(DateTimeOffset))
            return DateTimeOffset.Parse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        if (type.IsEnum)
            return Enum.Parse(type, raw);

        return Convert.ChangeType(raw, type, CultureInfo.InvariantCulture);
    }
}