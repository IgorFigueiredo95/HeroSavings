using System.Data;
using System.Globalization;
using System.Text;
using ExcelDataReader;
using HeroSavings.Application.Abstractions;
using HeroSavings.Application.Import;
using HeroSavings.Domain.Enums;

namespace HeroSavings.Infrastructure.Import;

public sealed class ExcelTransactionReader : IExcelTransactionReader
{
    private static readonly string[] RequiredHeaders =
    [
        "amount",
        "currency",
        "occurredat",
        "description",
        "direction",
        "movementtype"
    ];

    public Task<IReadOnlyCollection<ImportTransactionRow>> ReadAsync(Stream file, CancellationToken cancellationToken)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        using IExcelDataReader reader = ExcelReaderFactory.CreateReader(file);
        DataSet dataSet = reader.AsDataSet();

        if (dataSet.Tables.Count == 0)
        {
            return Task.FromResult<IReadOnlyCollection<ImportTransactionRow>>(Array.Empty<ImportTransactionRow>());
        }

        DataTable table = dataSet.Tables[0];
        if (table.Rows.Count == 0)
        {
            return Task.FromResult<IReadOnlyCollection<ImportTransactionRow>>(Array.Empty<ImportTransactionRow>());
        }

        Dictionary<string, int> headers = ReadHeaders(table.Rows[0]);

        foreach (string requiredHeader in RequiredHeaders)
        {
            if (!headers.ContainsKey(requiredHeader))
            {
                throw new InvalidDataException($"Missing required Excel header '{requiredHeader}'.");
            }
        }

        List<ImportTransactionRow> rows = [];

        for (int rowIndex = 1; rowIndex < table.Rows.Count; rowIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            DataRow row = table.Rows[rowIndex];
            if (IsBlank(row))
            {
                continue;
            }

            rows.Add(new ImportTransactionRow(
                RowNumber: rowIndex + 1,
                Amount: ParseDecimal(GetValue(row, headers["amount"])),
                Currency: ParseString(GetValue(row, headers["currency"])),
                OccurredAt: ParseDateTimeOffset(GetValue(row, headers["occurredat"])),
                Description: ParseString(GetValue(row, headers["description"])),
                Direction: ParseDirection(GetValue(row, headers["direction"])),
                MovementTypeName: ParseString(GetValue(row, headers["movementtype"]))));
        }

        return Task.FromResult<IReadOnlyCollection<ImportTransactionRow>>(rows);
    }

    private static Dictionary<string, int> ReadHeaders(DataRow headerRow)
    {
        Dictionary<string, int> headers = new(StringComparer.OrdinalIgnoreCase);

        for (int index = 0; index < headerRow.ItemArray.Length; index++)
        {
            string? rawHeader = ParseString(headerRow[index]);
            if (string.IsNullOrWhiteSpace(rawHeader))
            {
                continue;
            }

            headers[NormalizeHeader(rawHeader)] = index;
        }

        return headers;
    }

    private static string NormalizeHeader(string header)
    {
        string compact = new(header
            .Trim()
            .Where(char.IsLetterOrDigit)
            .ToArray());

        return compact.ToLowerInvariant() switch
        {
            "occurreddatetime" => "occurredat",
            "occurreddate" => "occurredat",
            "date" => "occurredat",
            "movementtypename" => "movementtype",
            "type" => "movementtype",
            _ => compact.ToLowerInvariant()
        };
    }

    private static bool IsBlank(DataRow row)
    {
        return row.ItemArray.All(value => value is null or DBNull || string.IsNullOrWhiteSpace(value.ToString()));
    }

    private static object? GetValue(DataRow row, int index)
    {
        return row[index] is DBNull ? null : row[index];
    }

    private static string? ParseString(object? value)
    {
        return value?.ToString()?.Trim();
    }

    private static decimal? ParseDecimal(object? value)
    {
        if (value is null)
        {
            return null;
        }

        if (value is decimal decimalValue)
        {
            return decimalValue;
        }

        if (value is double doubleValue)
        {
            return Convert.ToDecimal(doubleValue, CultureInfo.InvariantCulture);
        }

        return decimal.TryParse(value.ToString(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal parsed)
            ? parsed
            : null;
    }

    private static DateTimeOffset? ParseDateTimeOffset(object? value)
    {
        if (value is null)
        {
            return null;
        }

        if (value is DateTime dateTime)
        {
            return new DateTimeOffset(DateTime.SpecifyKind(dateTime, DateTimeKind.Unspecified), TimeSpan.FromHours(-3));
        }

        if (value is double serialDate)
        {
            DateTime fromSerial = DateTime.FromOADate(serialDate);
            return new DateTimeOffset(DateTime.SpecifyKind(fromSerial, DateTimeKind.Unspecified), TimeSpan.FromHours(-3));
        }

        return DateTimeOffset.TryParse(value.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset parsed)
            ? parsed
            : null;
    }

    private static MovementDirection? ParseDirection(object? value)
    {
        string? text = ParseString(value);

        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        return text.Trim().ToLowerInvariant() switch
        {
            "income" => MovementDirection.Income,
            "entrada" => MovementDirection.Income,
            "expense" => MovementDirection.Expense,
            "saida" => MovementDirection.Expense,
            "outcome" => MovementDirection.Expense,
            _ => Enum.TryParse(text, ignoreCase: true, out MovementDirection direction) ? direction : null
        };
    }
}
