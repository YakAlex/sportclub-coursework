using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SportClub.Data;
using SportClub.Data.Entities;

namespace SportClub.Core.Services;

/// <summary>Базовий клас сервісів: доступ до фабрики контекстів, годинника та безпечного збереження.</summary>
public abstract class ServiceBase(SportClubDb db, IClock clock)
{
    protected SportClubDb Db { get; } = db;
    protected IClock Clock { get; } = clock;

    /// <summary>SaveChanges з перетворенням помилок БД на зрозумілі повідомлення.</summary>
    protected static void Save(SportClubContext ctx)
    {
        try { ctx.SaveChanges(); }
        catch (Exception ex) when (ex is DbUpdateException or InvalidOperationException) { throw DbErrors.Translate(ex); }
    }

    /// <summary>Видалення за ключем; при конфлікті FK викликається describeConflict для детального повідомлення.</summary>
    protected void DeleteById<T>(int id, Func<SportClubContext, string> describeConflict) where T : class
    {
        using var ctx = Db.Create();
        var entity = ctx.Set<T>().Find(id) ?? throw new BusinessRuleException("Запис не знайдено — можливо, його вже видалено.");
        ctx.Remove(entity);
        try { ctx.SaveChanges(); }
        catch (DbUpdateException ex) when (DbErrors.IsDeleteConflict(ex))
        {
            using var ctx2 = Db.Create();
            throw new BusinessRuleException(describeConflict(ctx2), ex);
        }
        catch (DbUpdateException ex) { throw DbErrors.Translate(ex); }
    }

    protected static string Text(string? s) => s?.Trim() ?? "";

    /// <summary>Пошуковий рядок → слова для часткового збігу.</summary>
    protected static string[] Words(string? s) =>
        string.IsNullOrWhiteSpace(s) ? [] : s.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

/// <summary>Повторно використовувані умови запитів (транслюються EF Core у SQL).</summary>
public static class Q
{
    /// <summary>Абонемент чинний на дату: діючий, дата в межах дії, не заморожений.</summary>
    public static Expression<Func<Membership, bool>> ActiveOn(DateOnly day) =>
        ms => ms.Status == MembershipStatus.Active && ms.StartDate <= day && ms.EndDate >= day
              && !ms.Freezes.Any(f => f.StartDate <= day && f.EndDate >= day);

    public static DateTime Start(this DateOnly d) => d.ToDateTime(TimeOnly.MinValue);
    public static DateTime NextDay(this DateOnly d) => d.AddDays(1).ToDateTime(TimeOnly.MinValue);

    public static string ShortName(string last, string first) => $"{last} {first}";
    public static string Initials(string last, string first, string? middle) =>
        $"{last} {first[..1]}." + (string.IsNullOrEmpty(middle) ? "" : $" {middle[..1]}.");
}
