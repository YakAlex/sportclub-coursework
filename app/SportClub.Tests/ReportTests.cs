using System.Data;
using Microsoft.EntityFrameworkCore;
using SportClub.Core;
using SportClub.Core.Reports;
using SportClub.Data;

namespace SportClub.Tests;

/// <summary>
/// Кожен звітний запит (LINQ → SQL) порівнюється з незалежно написаним SQL-запитом до тієї ж БД.
/// Порівнюються агрегати, тому тести стійкі до змін даних іншими тестами.
/// </summary>
[Collection("db")]
public sealed class ReportTests(DbFixture f)
{
    private SportClubServices S => f.S;

    private ReportResult Run(string key, params (string Name, object? Value)[] overrides)
    {
        var info = S.Reports.Catalog().Single(r => r.Key == key);
        var args = info.Params.ToDictionary(p => p.Name, p => p.Default);
        foreach (var (n, v) in overrides) args[n] = v;
        var r = S.Reports.Run(key, args);
        Assert.Contains("SELECT", r.Sql);
        return r;
    }

    private static decimal Sum(DataTable t, string col, bool skipTotal = false) =>
        t.Rows.Cast<DataRow>().Where(r => !skipTotal || (string)r[0] != "УСЬОГО").Sum(r => r[col] is DBNull ? 0 : Convert.ToDecimal(r[col]));

    [Fact]
    public void Catalog_HasTenReports_AllRun()
    {
        var catalog = S.Reports.Catalog();
        Assert.Equal(10, catalog.Count);
        foreach (var r in catalog) Run(r.Key);
    }

    [Fact]
    public void Schedule_MatchesSql()
    {
        var r = Run("schedule", ("from", new DateOnly(2026, 12, 7)), ("to", new DateOnly(2026, 12, 13)), ("trainer", 1));
        Assert.Equal(f.Scalar<int>("SELECT COUNT(*) FROM Schedule WHERE TrainerId = 1 AND StartTime >= '2026-12-07' AND StartTime < '2026-12-14'"), r.Table.Rows.Count);
        Assert.Equal(f.Scalar<int>("""
            SELECT COUNT(*) FROM Bookings b JOIN Schedule s ON s.ScheduleId = b.ScheduleId
            WHERE s.TrainerId = 1 AND b.Status <> 'Cancelled' AND s.StartTime >= '2026-12-07' AND s.StartTime < '2026-12-14'
            """), Sum(r.Table, "Записано"));
        Assert.Contains("INNER JOIN", r.Sql);
    }

    [Fact]
    public void Fill_IsTopNSortedDescending()
    {
        var r = Run("fill", ("top", 10));
        Assert.True(r.Table.Rows.Count <= 10);
        var fills = r.Table.Rows.Cast<DataRow>().Select(x => (decimal)x["Заповненість, %"]).ToList();
        Assert.Equal(fills.OrderByDescending(x => x), fills);
    }

    [Fact]
    public void RevenuePivot_TotalMatchesSql()
    {
        var r = Run("revenue", ("from", new DateOnly(2026, 8, 1)), ("to", new DateOnly(2026, 12, 5)), ("method", Data.Entities.PaymentMethod.Card));
        var total = r.Table.Rows.Cast<DataRow>().Single(x => (string)x[0] == "УСЬОГО");
        var expected = f.Scalar<decimal>("SELECT SUM(Amount) FROM Payments WHERE Method = 'Card' AND PaymentDate >= '2026-08-01' AND PaymentDate < '2026-12-06'");
        Assert.Equal(expected, (decimal)total["Разом, грн"]);
        Assert.Equal(expected, Sum(r.Table, "Разом, грн", skipTotal: true));
        Assert.Contains("GROUP BY", r.Sql);
    }

    [Fact]
    public void Expiring_MatchesSql()
    {
        var r = Run("expiring", ("days", 14), ("notRenewed", false));
        Assert.Equal(f.Scalar<int>("SELECT COUNT(*) FROM Memberships WHERE Status = 'Active' AND EndDate BETWEEN '2026-12-05' AND '2026-12-19'"), r.Table.Rows.Count);
    }

    [Fact]
    public void Debts_MatchesSql_AndUsesHaving()
    {
        var r = Run("debts", ("minDebt", 1m));
        var expected = f.Scalar<decimal>("""
            SELECT SUM(m.Price - ISNULL(p.Paid, 0)) FROM Memberships m
            OUTER APPLY (SELECT SUM(Amount) AS Paid FROM Payments WHERE MembershipId = m.MembershipId) p
            WHERE m.Status = 'Active' AND m.Price - ISNULL(p.Paid, 0) >= 1
            """);
        Assert.Equal(expected, Sum(r.Table, "Борг, грн"));
        Assert.Contains("HAVING", r.Sql);
    }

    [Fact]
    public void Trainers_ClassCountMatchesSql()
    {
        var r = Run("trainers", ("from", new DateOnly(2026, 11, 2)), ("to", new DateOnly(2026, 11, 30)));
        Assert.Equal(f.Scalar<int>("SELECT COUNT(*) FROM Schedule WHERE StartTime >= '2026-11-02' AND StartTime < '2026-12-01'"), (int)Sum(r.Table, "Занять"));
        Assert.Equal(1, r.Table.Rows[0]["Місце"]);
    }

    [Fact]
    public void Attendance_MatchesSql()
    {
        var r = Run("attendance", ("from", new DateOnly(2026, 11, 2)), ("to", new DateOnly(2026, 11, 30)));
        Assert.Equal(f.Scalar<int>("""
            SELECT COUNT(*) FROM Bookings b JOIN Schedule s ON s.ScheduleId = b.ScheduleId
            WHERE b.Status = 'Attended' AND s.StartTime >= '2026-11-02' AND s.StartTime < '2026-12-01'
            """), (int)Sum(r.Table, "Прийшли"));
    }

    [Fact]
    public void Inactive_MatchesNotExistsSql()
    {
        var r = Run("inactive", ("from", new DateOnly(2026, 11, 16)), ("to", new DateOnly(2026, 12, 5)), ("onlyActive", false));
        Assert.Equal(f.Scalar<int>("""
            SELECT COUNT(*) FROM Members m WHERE NOT EXISTS (SELECT 1 FROM Bookings b JOIN Schedule s ON s.ScheduleId = b.ScheduleId
              WHERE b.MemberId = m.MemberId AND b.Status <> 'Cancelled' AND s.StartTime >= '2026-11-16' AND s.StartTime < '2026-12-06')
            """), r.Table.Rows.Count);
        Assert.Contains("NOT EXISTS", r.Sql);
    }

    [Fact]
    public void HallsPivot_TotalClassesMatchesSql()
    {
        var r = Run("halls", ("from", new DateOnly(2026, 11, 2)), ("to", new DateOnly(2026, 11, 29)));
        var total = r.Table.Rows.Cast<DataRow>().Single(x => (string)x[0] == "УСЬОГО");
        Assert.Equal(f.Scalar<int>("SELECT COUNT(*) FROM Schedule WHERE StartTime >= '2026-11-02' AND StartTime < '2026-11-30'"), (int)total["Занять"]);
        Assert.Equal(f.Scalar<int>("SELECT SUM(DurationMin) FROM Schedule WHERE StartTime >= '2026-11-02' AND StartTime < '2026-11-30'") / 60m,
            (decimal)total["Разом, год"], 0);
    }

    [Fact]
    public void Demography_TotalEqualsMembers()
    {
        var r = Run("demography", ("onlyActive", false));
        var total = r.Table.Rows.Cast<DataRow>().Single(x => (string)x[0] == "УСЬОГО");
        Assert.Equal(f.Scalar<int>("SELECT COUNT(*) FROM Members"), (int)total["Разом"]);
    }

    [Fact]
    public void InvalidPeriod_IsValidationError()
    {
        Assert.Throws<ValidationException>(() => Run("schedule", ("from", new DateOnly(2026, 12, 10)), ("to", new DateOnly(2026, 12, 1))));
    }

    [Fact]
    public void Dashboard_Loads()
    {
        var d = S.Dashboard.Load();
        Assert.Equal(f.Scalar<int>("SELECT COUNT(*) FROM Members"), d.Members);
        Assert.Equal(f.Scalar<int>("SELECT COUNT(*) FROM Schedule WHERE CAST(StartTime AS DATE) = '2026-12-05'"), d.ClassesToday);
        Assert.Equal(6, d.RevenueByMonth.Count);
        Assert.True(d.ActiveMemberships > 0);
        // Сума боргів на головній збігається зі звітом «Боржники» (скасовані абонементи не враховуються)
        Assert.Equal(Sum(Run("debts", ("minDebt", 0.01m)).Table, "Борг, грн"), d.DebtTotal);
    }

    /// <summary>Модель EF (Fluent API) відповідає фізичній схемі: кожен стовпець і таблиця існують у БД.</summary>
    [Fact]
    public void EfModel_MatchesDatabaseSchema()
    {
        using var ctx = S.Db.Create();
        foreach (var et in ctx.Model.GetEntityTypes())
        {
            var table = et.GetTableName() ?? et.GetViewName()!;
            var obj = Microsoft.EntityFrameworkCore.Metadata.StoreObjectIdentifier.Create(et, et.GetTableName() is null
                ? Microsoft.EntityFrameworkCore.Metadata.StoreObjectType.View : Microsoft.EntityFrameworkCore.Metadata.StoreObjectType.Table)!.Value;
            foreach (var p in et.GetProperties())
            {
                var col = p.GetColumnName(obj)!;
                var nullable = f.Scalar<string>($"SELECT IS_NULLABLE FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = '{table}' AND COLUMN_NAME = '{col}'");
                Assert.False(string.IsNullOrEmpty(nullable), $"{table}.{col} відсутній у БД");
                if (et.GetTableName() is not null) Assert.Equal(p.IsNullable ? "YES" : "NO", nullable);
            }
        }
        Assert.Equal(f.Scalar<int>("SELECT COUNT(*) FROM sys.foreign_keys"),
            ctx.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()).Count());
    }
}
