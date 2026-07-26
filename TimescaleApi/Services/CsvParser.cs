using System.Globalization;
using TimescaleApi.Models.Entities;

namespace TimescaleApi.Services;

public sealed class CsvParseResult
{
    public bool IsValid { get; init; }
    public IReadOnlyList<ValueRecord> Records { get; init; } = Array.Empty<ValueRecord>();
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();
}

public interface ICsvParser
{
    CsvParseResult Parse(Stream stream, string fileName);
}

public class CsvParser : ICsvParser
{
    private static readonly DateTimeOffset MinAllowedDate = new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private const string ExpectedHeader = "Date;ExecutionTime;Value";
    private const string DateFormat = "yyyy-MM-ddTHH-mm-ss.ffffZ";

    public CsvParseResult Parse(Stream stream, string fileName)
    {
        var errors = new List<string>();
        var records = new List<ValueRecord>();

        using var reader = new StreamReader(stream, leaveOpen: true);
        var header = reader.ReadLine();

        if (header is null)
        {
            return Invalid("Файл пуст.");
        }

        if (!string.Equals(header.Trim(), ExpectedHeader, StringComparison.OrdinalIgnoreCase))
        {
            errors.Add($"Некорректный заголовок CSV. Ожидается: '{ExpectedHeader}'.");
        }

        var now = DateTimeOffset.UtcNow;
        var lineNumber = 1;

        while (true)
        {
            var line = reader.ReadLine();
            if (line is null)
            {
                break;
            }

            lineNumber++;

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var parts = line.Split(';');
            if (parts.Length != 3)
            {
                errors.Add($"Строка {lineNumber}: ожидается 3 поля, получено {parts.Length}.");
                continue;
            }

            var dateRaw = parts[0].Trim();
            var executionTimeRaw = parts[1].Trim();
            var valueRaw = parts[2].Trim();

            if (string.IsNullOrWhiteSpace(dateRaw)
                || string.IsNullOrWhiteSpace(executionTimeRaw)
                || string.IsNullOrWhiteSpace(valueRaw))
            {
                errors.Add($"Строка {lineNumber}: отсутствие одного из значений недопустимо.");
                continue;
            }

            if (!TryParseDate(dateRaw, out var date))
            {
                errors.Add($"Строка {lineNumber}: Date имеет неверный формат. Ожидается '{DateFormat}'.");
                continue;
            }

            if (!double.TryParse(executionTimeRaw, NumberStyles.Float, CultureInfo.InvariantCulture, out var executionTime))
            {
                errors.Add($"Строка {lineNumber}: ExecutionTime должно быть числом.");
                continue;
            }

            if (!double.TryParse(valueRaw, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            {
                errors.Add($"Строка {lineNumber}: Value должно быть числом.");
                continue;
            }

            if (date > now)
            {
                errors.Add($"Строка {lineNumber}: Date не может быть позже текущей даты.");
            }

            if (date < MinAllowedDate)
            {
                errors.Add($"Строка {lineNumber}: Date не может быть раньше 01.01.2000.");
            }

            if (executionTime < 0)
            {
                errors.Add($"Строка {lineNumber}: ExecutionTime не может быть меньше 0.");
            }

            if (value < 0)
            {
                errors.Add($"Строка {lineNumber}: Value не может быть меньше 0.");
            }

            records.Add(new ValueRecord
            {
                FileName = fileName,
                Date = date,
                ExecutionTime = executionTime,
                Value = value
            });
        }

        if (records.Count < 1)
        {
            errors.Add("Количество строк не может быть меньше 1.");
        }

        if (records.Count > 10_000)
        {
            errors.Add("Количество строк не может быть больше 10 000.");
        }

        if (errors.Count > 0)
        {
            return new CsvParseResult
            {
                IsValid = false,
                Errors = errors
            };
        }

        return new CsvParseResult
        {
            IsValid = true,
            Records = records
        };
    }

    private static bool TryParseDate(string raw, out DateTimeOffset date)
    {
        // Format: yyyy-MM-ddTHH-mm-ss.ffffZ (hyphens instead of colons in time)
        if (DateTimeOffset.TryParseExact(
                raw,
                DateFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out date))
        {
            return true;
        }

        // Also accept standard ISO-8601 with colons for convenience
        if (DateTimeOffset.TryParse(
                raw,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out date))
        {
            return true;
        }

        date = default;
        return false;
    }

    private static CsvParseResult Invalid(string error) =>
        new()
        {
            IsValid = false,
            Errors = new[] { error }
        };
}
