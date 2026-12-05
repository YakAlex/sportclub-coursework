using System.ComponentModel;
using System.Data;
using System.Reflection;

namespace SportClub.Core.Reports;

/// <summary>Тип параметра звіту (визначає елемент керування у формі).</summary>
public enum ParamKind { Date, Integer, Decimal, Bool, Trainer, Hall, Activity, Level, PaymentMethod }

/// <summary>Опис параметра звіту.</summary>
public sealed record ReportParam(string Name, string Label, ParamKind Kind, object? Default = null, decimal Min = 0, decimal Max = 100000);

/// <summary>Опис звіту (запиту) для вкладки «Запити та звіти».</summary>
public sealed record ReportInfo(string Key, string Title, string Description, IReadOnlyList<ReportParam> Params);

/// <summary>Результат виконання запиту: таблиця, текст SQL (ToQueryString) і короткий підсумок.</summary>
public sealed class ReportResult
{
    public required string Title { get; init; }
    public required DataTable Table { get; init; }
    public required string Sql { get; init; }
    public string? Summary { get; init; }
}

/// <summary>Аргументи запиту з типізованим доступом.</summary>
public sealed class ReportArgs(IDictionary<string, object?> values)
{
    public DateOnly Date(string n) => values[n] switch { DateOnly d => d, DateTime dt => DateOnly.FromDateTime(dt), _ => throw new ArgumentException(n) };
    public int Int(string n) => Convert.ToInt32(values[n]);
    public decimal Dec(string n) => Convert.ToDecimal(values[n]);
    public bool Bool(string n) => values[n] is true;
    public T? Opt<T>(string n) where T : struct => values.TryGetValue(n, out var v) && v is T t ? t : null;
}

public static class DataTableExtensions
{
    /// <summary>Перетворює список рядків-записів на DataTable із заголовками з DisplayName.</summary>
    public static DataTable ToDataTable<T>(this IEnumerable<T> rows)
    {
        var props = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.GetCustomAttribute<BrowsableAttribute>()?.Browsable != false).ToArray();
        var table = new DataTable();
        foreach (var p in props)
        {
            var type = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
            table.Columns.Add(p.GetCustomAttribute<DisplayNameAttribute>()?.DisplayName ?? p.Name, type);
        }
        foreach (var r in rows)
            table.Rows.Add(props.Select(p => p.GetValue(r) ?? DBNull.Value).ToArray());
        return table;
    }
}
