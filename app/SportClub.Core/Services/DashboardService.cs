using Microsoft.EntityFrameworkCore;
using SportClub.Data;
using SportClub.Data.Entities;

namespace SportClub.Core.Services;

public sealed record TodayClass(DateTime Start, DateTime End, string Activity, string Trainer, string Hall, int Booked, int Max);

public sealed class DashboardData
{
    public int Members { get; init; }
    public int ActiveMemberships { get; init; }
    public int ClassesToday { get; init; }
    public int BookingsToday { get; init; }
    public decimal RevenueMonth { get; init; }
    public decimal DebtTotal { get; init; }
    public int ExpiringWeek { get; init; }
    public IReadOnlyList<TodayClass> Today { get; init; } = [];
    public IReadOnlyList<(string Label, decimal Value)> RevenueByMonth { get; init; } = [];
    public IReadOnlyList<(string Label, decimal Value)> TopActivities { get; init; } = [];
}

/// <summary>Показники головної сторінки.</summary>
public sealed class DashboardService(SportClubDb db, IClock clock) : ServiceBase(db, clock)
{
    public DashboardData Load()
    {
        using var ctx = Db.Create();
        var today = Clock.Today; var now = Clock.Now;
        var dayStart = today.Start(); var dayEnd = today.NextDay();
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var todayClasses = ctx.ScheduleDetails.AsNoTracking().Where(s => s.StartTime >= dayStart && s.StartTime < dayEnd)
            .OrderBy(s => s.StartTime).ToList();

        var sixFrom = monthStart.AddMonths(-5).Start();
        var revenue = ctx.Payments.Where(p => p.PaymentDate >= sixFrom)
            .GroupBy(p => new { p.PaymentDate.Year, p.PaymentDate.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Sum = g.Sum(p => p.Amount) }).ToList();
        var months = Enumerable.Range(0, 6).Select(i => monthStart.AddMonths(i - 5))
            .Select(m => (Label: Labels.Month(m.Month, m.Year)[..3] + " " + (m.Year % 100).ToString("00"),
                          Value: revenue.Where(r => r.Year == m.Year && r.Month == m.Month).Sum(r => r.Sum))).ToList();

        var from30 = now.AddDays(-30);
        var top = ctx.Bookings.Where(b => b.Status == BookingStatus.Attended && b.Schedule.StartTime >= from30 && b.Schedule.StartTime < now)
            .GroupBy(b => b.Schedule.Activity.Name).Select(g => new { g.Key, N = g.Count() })
            .OrderByDescending(x => x.N).Take(6).ToList();

        var weekEnd = today.AddDays(7);
        return new DashboardData
        {
            Members = ctx.Members.Count(),
            ActiveMemberships = ctx.Memberships.Count(Q.ActiveOn(today)),
            ClassesToday = todayClasses.Count,
            BookingsToday = todayClasses.Sum(s => s.Booked),
            RevenueMonth = ctx.Payments.Where(p => p.PaymentDate >= monthStart.Start() && p.PaymentDate < dayEnd).Sum(p => p.Amount),
            DebtTotal = ctx.Memberships.Where(ms => ms.Status == MembershipStatus.Active)
                .Select(ms => ms.Price - ms.Payments.Sum(p => p.Amount)).Where(d => d > 0).Sum(),
            ExpiringWeek = ctx.Memberships.Count(ms => ms.Status == MembershipStatus.Active && ms.EndDate >= today && ms.EndDate <= weekEnd),
            Today = todayClasses.Select(s => new TodayClass(s.StartTime, s.EndTime, s.Activity, s.Trainer, s.Hall, s.Booked, s.MaxParticipants)).ToList(),
            RevenueByMonth = months,
            TopActivities = top.Select(x => (x.Key, (decimal)x.N)).ToList(),
        };
    }
}

/// <summary>Усі сервіси застосунку (точка входу для UI та тестів).</summary>
public sealed class SportClubServices(SportClubDb db, IClock clock)
{
    public SportClubDb Db { get; } = db;
    public IClock Clock { get; } = clock;
    public MemberService Members { get; } = new(db, clock);
    public TrainerService Trainers { get; } = new(db, clock);
    public HallService Halls { get; } = new(db, clock);
    public ActivityService Activities { get; } = new(db, clock);
    public MembershipTypeService Types { get; } = new(db, clock);
    public MembershipService Memberships { get; } = new(db, clock);
    public FreezeService Freezes { get; } = new(db, clock);
    public PaymentService Payments { get; } = new(db, clock);
    public ScheduleService Schedule { get; } = new(db, clock);
    public BookingService Bookings { get; } = new(db, clock);
    public Reports.ReportService Reports { get; } = new(db, clock);
    public DashboardService Dashboard { get; } = new(db, clock);

    /// <summary>Перевірка з'єднання з БД (для стартового екрана).</summary>
    public string? CheckConnection()
    {
        try
        {
            using var ctx = Db.Create();
            if (!ctx.Database.CanConnect())
                return "Не вдалося підключитися до БД SportClubKR. Перевірте, що SQL Server запущено і БД створено скриптом db\\reset_db.cmd.";
            _ = ctx.Halls.Any();   // перевірка, що схему створено
            return null;
        }
        catch (Exception ex) { return DbErrors.Translate(ex).Message; }
    }
}
