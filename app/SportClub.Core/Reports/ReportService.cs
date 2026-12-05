using System.ComponentModel;
using System.Data;
using Microsoft.EntityFrameworkCore;
using SportClub.Core.Services;
using SportClub.Data;
using SportClub.Data.Entities;

namespace SportClub.Core.Reports;

/// <summary>
/// Інформаційно-пошукові запити (вкладка «Запити та звіти»).
/// Кожен запит будується як IQueryable (LINQ), його SQL отримується через ToQueryString(),
/// а результат перетворюється на DataTable для показу в таблиці.
/// </summary>
public sealed class ReportService(SportClubDb db, IClock clock) : ServiceBase(db, clock)
{
    public IReadOnlyList<ReportInfo> Catalog()
    {
        var today = Clock.Today;
        return
        [
            new("schedule", "1. Розклад занять з деталями",
                "Заняття за період з назвами виду заняття, тренера й залу та кількістю записаних (з'єднання 4 таблиць).",
                [new("from", "Період з", ParamKind.Date, today), new("to", "по", ParamKind.Date, today.AddDays(6)),
                 new("trainer", "Тренер", ParamKind.Trainer), new("hall", "Зал", ParamKind.Hall)]),
            new("fill", "2. Заповненість занять (топ-N)",
                "Найбільш заповнені заняття: записано / місць, % заповненості.",
                [new("from", "Період з", ParamKind.Date, today.AddDays(-30)), new("to", "по", ParamKind.Date, today.AddDays(7)),
                 new("activity", "Вид заняття", ParamKind.Activity), new("top", "Кількість (N)", ParamKind.Integer, 15, 1, 500)]),
            new("revenue", "3. Зведена таблиця: дохід за місяцями × тип абонемента",
                "Сума оплат, згрупована за місяцем і типом абонемента, з підсумками по рядках і стовпцях.",
                [new("from", "Період з", ParamKind.Date, new DateOnly(today.Year, today.Month, 1).AddMonths(-5)), new("to", "по", ParamKind.Date, today),
                 new("method", "Спосіб оплати", ParamKind.PaymentMethod)]),
            new("expiring", "4. Абонементи, що спливають",
                "Абонементи, термін дії яких закінчується протягом N днів, з контактами клієнтів (для дзвінків-нагадувань).",
                [new("days", "Протягом днів", ParamKind.Integer, 14, 1, 365), new("notRenewed", "Лише без продовження", ParamKind.Bool, true)]),
            new("debts", "5. Боржники (GROUP BY + HAVING)",
                "Абонементи, за якими сума оплат менша за ціну, з розміром боргу.",
                [new("minDebt", "Борг не менше, грн", ParamKind.Decimal, 1m, 0, 100000)]),
            new("trainers", "6. Рейтинг тренерів",
                "Кількість занять, записів, середня заповненість і відвідуваність за період.",
                [new("from", "Період з", ParamKind.Date, today.AddDays(-34)), new("to", "по", ParamKind.Date, today)]),
            new("attendance", "7. Відвідуваність за видами занять і рівнями",
                "Скільки клієнтів прийшло / не прийшло на заняття кожного виду (лише заняття, що вже відбулися).",
                [new("from", "Період з", ParamKind.Date, today.AddDays(-34)), new("to", "по", ParamKind.Date, today),
                 new("level", "Рівень", ParamKind.Level)]),
            new("inactive", "8. Клієнти без жодного запису за період",
                "Клієнти, які не записувалися на заняття у вказаний період (NOT EXISTS) — кандидати для повернення.",
                [new("from", "Період з", ParamKind.Date, today.AddDays(-21)), new("to", "по", ParamKind.Date, today),
                 new("onlyActive", "Лише з чинним абонементом", ParamKind.Bool, true)]),
            new("halls", "9. Зведена таблиця: завантаженість залів за днями тижня",
                "Сумарна тривалість занять (год) у кожному залі за днями тижня.",
                [new("from", "Період з", ParamKind.Date, today.AddDays(-28)), new("to", "по", ParamKind.Date, today.AddDays(-1))]),
            new("demography", "10. Клієнти за віковими групами і статтю",
                "Кількість клієнтів у вікових групах (зведена таблиця стать × вік).",
                [new("onlyActive", "Лише з чинним абонементом", ParamKind.Bool, false)]),
        ];
    }

    public ReportResult Run(string key, IDictionary<string, object?> values)
    {
        var a = new ReportArgs(values);
        var title = Catalog().First(r => r.Key == key).Title;
        using var ctx = Db.Create();
        try
        {
            var (table, sql, summary) = key switch
            {
                "schedule" => Schedule(ctx, a),
                "fill" => Fill(ctx, a),
                "revenue" => Revenue(ctx, a),
                "expiring" => Expiring(ctx, a),
                "debts" => Debts(ctx, a),
                "trainers" => Trainers(ctx, a),
                "attendance" => Attendance(ctx, a),
                "inactive" => Inactive(ctx, a),
                "halls" => Halls(ctx, a),
                "demography" => Demography(ctx, a),
                _ => throw new ArgumentException("Невідомий звіт " + key),
            };
            return new ReportResult { Title = title, Table = table, Sql = sql, Summary = summary };
        }
        catch (Exception ex) when (ex is not BusinessRuleException and not ArgumentException) { throw DbErrors.Translate(ex); }
    }

    private static void CheckPeriod(DateOnly from, DateOnly to)
    {
        if (to < from) throw new ValidationException("to", "Кінець періоду не може бути раніше за початок.");
    }

    // ---------------------------------------------------------------- 1
    public sealed record ScheduleReportRow(
        [property: DisplayName("Дата і час")] DateTime Start, [property: DisplayName("День")] string Day,
        [property: DisplayName("Заняття")] string Activity, [property: DisplayName("Рівень")] string Level,
        [property: DisplayName("Тренер")] string Trainer, [property: DisplayName("Зал")] string Hall,
        [property: DisplayName("Хв")] int Duration, [property: DisplayName("Місць")] int Max,
        [property: DisplayName("Записано")] int Booked, [property: DisplayName("Вільно")] int Free);

    private static (DataTable, string, string?) Schedule(SportClubContext ctx, ReportArgs a)
    {
        var from = a.Date("from"); var to = a.Date("to"); CheckPeriod(from, to);
        var f = from.Start(); var t = to.NextDay();
        int? trainer = a.Opt<int>("trainer"), hall = a.Opt<int>("hall");
        var q = from s in ctx.Schedule
                join act in ctx.Activities on s.ActivityId equals act.ActivityId
                join tr in ctx.Trainers on s.TrainerId equals tr.TrainerId
                join h in ctx.Halls on s.HallId equals h.HallId
                where s.StartTime >= f && s.StartTime < t
                      && (trainer == null || s.TrainerId == trainer)
                      && (hall == null || s.HallId == hall)
                orderby s.StartTime, h.Name
                select new
                {
                    s.StartTime, Activity = act.Name, act.Level, Trainer = tr.LastName + " " + tr.FirstName, Hall = h.Name,
                    s.DurationMin, s.MaxParticipants,
                    Booked = ctx.Bookings.Count(b => b.ScheduleId == s.ScheduleId && b.Status != BookingStatus.Cancelled),
                };
        var sql = q.ToQueryString();
        var rows = q.ToList().Select(x => new ScheduleReportRow(x.StartTime, Labels.DayShort(x.StartTime.DayOfWeek), x.Activity, x.Level.Ua(),
            x.Trainer, x.Hall, x.DurationMin, x.MaxParticipants, x.Booked, x.MaxParticipants - x.Booked)).ToList();
        return (rows.ToDataTable(), sql, $"Занять: {rows.Count}; записів: {rows.Sum(r => r.Booked)}; вільних місць: {rows.Sum(r => r.Free)}.");
    }

    // ---------------------------------------------------------------- 2
    public sealed record FillRow(
        [property: DisplayName("Дата і час")] DateTime Start, [property: DisplayName("Заняття")] string Activity,
        [property: DisplayName("Тренер")] string Trainer, [property: DisplayName("Зал")] string Hall,
        [property: DisplayName("Записано")] int Booked, [property: DisplayName("Місць")] int Max,
        [property: DisplayName("Заповненість, %")] decimal Fill);

    private static (DataTable, string, string?) Fill(SportClubContext ctx, ReportArgs a)
    {
        var from = a.Date("from"); var to = a.Date("to"); CheckPeriod(from, to);
        var f = from.Start(); var t = to.NextDay();
        int? act = a.Opt<int>("activity"); var top = a.Int("top");
        var q = ctx.ScheduleDetails
            .Where(s => s.StartTime >= f && s.StartTime < t && (act == null || s.ActivityId == act))
            .Select(s => new { s.StartTime, s.Activity, s.Trainer, s.Hall, s.Booked, s.MaxParticipants,
                               Fill = Math.Round(100.0m * s.Booked / s.MaxParticipants, 1) })
            .OrderByDescending(x => x.Fill).ThenBy(x => x.StartTime)
            .Take(top);
        var sql = q.ToQueryString();
        var rows = q.ToList().Select(x => new FillRow(x.StartTime, x.Activity, x.Trainer, x.Hall, x.Booked, x.MaxParticipants, x.Fill)).ToList();
        return (rows.ToDataTable(), sql, rows.Count == 0 ? null : $"Середня заповненість у вибірці: {rows.Average(r => r.Fill):0.0} %.");
    }

    // ---------------------------------------------------------------- 3 (зведена)
    private static (DataTable, string, string?) Revenue(SportClubContext ctx, ReportArgs a)
    {
        var from = a.Date("from"); var to = a.Date("to"); CheckPeriod(from, to);
        var f = from.Start(); var t = to.NextDay();
        var method = a.Opt<PaymentMethod>("method");
        var q = ctx.Payments.Where(p => p.PaymentDate >= f && p.PaymentDate < t && (method == null || p.Method == method))
            .GroupBy(p => new { p.PaymentDate.Year, p.PaymentDate.Month, Type = p.Membership.Type.Name })
            .Select(g => new { g.Key.Year, g.Key.Month, g.Key.Type, Sum = g.Sum(p => p.Amount), Count = g.Count() })
            .OrderBy(x => x.Year).ThenBy(x => x.Month);
        var sql = q.ToQueryString();
        var data = q.ToList();
        var types = data.GroupBy(x => x.Type).OrderByDescending(g => g.Sum(x => x.Sum)).Select(g => g.Key).ToList();
        var table = new DataTable();
        table.Columns.Add("Місяць", typeof(string));
        foreach (var type in types) table.Columns.Add(type, typeof(decimal));
        table.Columns.Add("Разом, грн", typeof(decimal));
        table.Columns.Add("Оплат", typeof(int));
        foreach (var m in data.GroupBy(x => (x.Year, x.Month)).OrderBy(g => g.Key))
        {
            var row = table.NewRow();
            row[0] = Labels.Month(m.Key.Month, m.Key.Year);
            foreach (var x in m) row[x.Type] = x.Sum;
            row["Разом, грн"] = m.Sum(x => x.Sum);
            row["Оплат"] = m.Sum(x => x.Count);
            table.Rows.Add(row);
        }
        var total = table.NewRow();
        total[0] = "УСЬОГО";
        foreach (var type in types) total[type] = data.Where(x => x.Type == type).Sum(x => x.Sum);
        total["Разом, грн"] = data.Sum(x => x.Sum);
        total["Оплат"] = data.Sum(x => x.Count);
        table.Rows.Add(total);
        return (table, sql, $"Дохід за період: {data.Sum(x => x.Sum):N2} грн, оплат: {data.Sum(x => x.Count)}.");
    }

    // ---------------------------------------------------------------- 4
    public sealed record ExpiringRow(
        [property: DisplayName("Клієнт")] string Member, [property: DisplayName("Телефон")] string Phone,
        [property: DisplayName("E-mail")] string? Email, [property: DisplayName("Тип абонемента")] string Type,
        [property: DisplayName("Закінчується")] DateOnly EndDate, [property: DisplayName("Залишилось днів")] int DaysLeft,
        [property: DisplayName("Використано занять")] string Visits, [property: DisplayName("Продовжено")] string Renewed);

    private (DataTable, string, string?) Expiring(SportClubContext ctx, ReportArgs a)
    {
        var today = Clock.Today; var until = today.AddDays(a.Int("days"));
        var notRenewed = a.Bool("notRenewed");
        var q = ctx.Memberships
            .Where(ms => ms.Status == MembershipStatus.Active && ms.EndDate >= today && ms.EndDate <= until)
            .Select(ms => new
            {
                ms.Member.LastName, ms.Member.FirstName, ms.Member.Phone, ms.Member.Email, Type = ms.Type.Name, ms.EndDate, ms.Type.VisitsLimit,
                Visits = ctx.Bookings.Count(b => b.MemberId == ms.MemberId && b.Status != BookingStatus.Cancelled
                                                 && DateOnly.FromDateTime(b.Schedule.StartTime) >= ms.StartDate
                                                 && DateOnly.FromDateTime(b.Schedule.StartTime) <= ms.EndDate),
                Renewed = ctx.Memberships.Any(x => x.MemberId == ms.MemberId && x.Status == MembershipStatus.Active && x.StartDate > ms.EndDate),
            });
        if (notRenewed) q = q.Where(x => !x.Renewed);
        q = q.OrderBy(x => x.EndDate).ThenBy(x => x.LastName);
        var sql = q.ToQueryString();
        var rows = q.ToList().Select(x => new ExpiringRow($"{x.LastName} {x.FirstName}", x.Phone, x.Email, x.Type, x.EndDate,
            x.EndDate.DayNumber - today.DayNumber, x.VisitsLimit is null ? $"{x.Visits}" : $"{x.Visits} з {x.VisitsLimit}",
            x.Renewed ? "так" : "ні")).ToList();
        return (rows.ToDataTable(), sql, $"Абонементів, що спливають до {until:dd.MM.yyyy}: {rows.Count}.");
    }

    // ---------------------------------------------------------------- 5
    public sealed record DebtRow(
        [property: DisplayName("Клієнт")] string Member, [property: DisplayName("Телефон")] string Phone,
        [property: DisplayName("Тип абонемента")] string Type, [property: DisplayName("Початок")] DateOnly Start,
        [property: DisplayName("Кінець")] DateOnly End, [property: DisplayName("Ціна, грн")] decimal Price,
        [property: DisplayName("Сплачено, грн")] decimal Paid, [property: DisplayName("Борг, грн")] decimal Debt,
        [property: DisplayName("Оплат")] int Payments);

    private static (DataTable, string, string?) Debts(SportClubContext ctx, ReportArgs a)
    {
        var minDebt = a.Dec("minDebt");
        var q = from ms in ctx.Memberships
                where ms.Status == MembershipStatus.Active
                join p in ctx.Payments on ms.MembershipId equals p.MembershipId into pays
                from p in pays.DefaultIfEmpty()
                group p by new { ms.MembershipId, ms.Member.LastName, ms.Member.FirstName, ms.Member.Phone, Type = ms.Type.Name, ms.StartDate, ms.EndDate, ms.Price }
                into g
                where g.Key.Price - (g.Sum(x => (decimal?)x!.Amount) ?? 0m) >= minDebt
                orderby g.Key.Price - (g.Sum(x => (decimal?)x!.Amount) ?? 0m) descending
                select new
                {
                    g.Key.LastName, g.Key.FirstName, g.Key.Phone, g.Key.Type, g.Key.StartDate, g.Key.EndDate, g.Key.Price,
                    Paid = g.Sum(x => (decimal?)x!.Amount) ?? 0m,
                    Count = g.Count(x => x != null),
                };
        var sql = q.ToQueryString();
        var rows = q.ToList().Select(x => new DebtRow($"{x.LastName} {x.FirstName}", x.Phone, x.Type, x.StartDate, x.EndDate,
            x.Price, x.Paid, x.Price - x.Paid, x.Count)).ToList();
        return (rows.ToDataTable(), sql, $"Боржників: {rows.Count}; загальна сума боргу: {rows.Sum(r => r.Debt):N2} грн.");
    }

    // ---------------------------------------------------------------- 6
    public sealed record TrainerRatingRow(
        [property: DisplayName("Місце")] int Rank, [property: DisplayName("Тренер")] string Trainer,
        [property: DisplayName("Занять")] int Classes, [property: DisplayName("Записів")] int Bookings,
        [property: DisplayName("Прийшли")] int Attended, [property: DisplayName("Не прийшли")] int NoShow,
        [property: DisplayName("Сер. заповненість, %")] decimal AvgFill, [property: DisplayName("Відвідуваність, %")] decimal Attendance);

    private static (DataTable, string, string?) Trainers(SportClubContext ctx, ReportArgs a)
    {
        var from = a.Date("from"); var to = a.Date("to"); CheckPeriod(from, to);
        var f = from.Start(); var t = to.NextDay();
        var q = ctx.ScheduleDetails.Where(s => s.StartTime >= f && s.StartTime < t)
            .GroupBy(s => new { s.TrainerId, s.Trainer })
            .Select(g => new
            {
                g.Key.Trainer, Classes = g.Count(), Booked = g.Sum(s => s.Booked), Attended = g.Sum(s => s.Attended), NoShow = g.Sum(s => s.NoShow),
                AvgFill = g.Average(s => 100.0m * s.Booked / s.MaxParticipants),
            })
            .OrderByDescending(x => x.Booked).ThenByDescending(x => x.AvgFill);
        var sql = q.ToQueryString();
        var rows = q.ToList().Select((x, i) => new TrainerRatingRow(i + 1, x.Trainer, x.Classes, x.Booked, x.Attended, x.NoShow,
            Math.Round(x.AvgFill, 1), x.Attended + x.NoShow == 0 ? 0 : Math.Round(100m * x.Attended / (x.Attended + x.NoShow), 1))).ToList();
        return (rows.ToDataTable(), sql, rows.Count == 0 ? null : $"Найбільше записів: {rows[0].Trainer} ({rows[0].Bookings}).");
    }

    // ---------------------------------------------------------------- 7
    public sealed record AttendanceRow(
        [property: DisplayName("Вид заняття")] string Activity, [property: DisplayName("Рівень")] string Level,
        [property: DisplayName("Занять")] int Classes, [property: DisplayName("Записів")] int Booked,
        [property: DisplayName("Прийшли")] int Attended, [property: DisplayName("Не прийшли")] int NoShow,
        [property: DisplayName("Відвідуваність, %")] decimal Pct, [property: DisplayName("Сер. на занятті")] decimal AvgPerClass);

    private (DataTable, string, string?) Attendance(SportClubContext ctx, ReportArgs a)
    {
        var from = a.Date("from"); var to = a.Date("to"); CheckPeriod(from, to);
        var f = from.Start(); var t = to.NextDay() < Clock.Now ? to.NextDay() : Clock.Now;   // лише заняття, що вже відбулися
        var level = a.Opt<ActivityLevel>("level");
        var q = ctx.ScheduleDetails.Where(s => s.StartTime >= f && s.StartTime < t && (level == null || s.Level == level))
            .GroupBy(s => new { s.Activity, s.Level })
            .Select(g => new { g.Key.Activity, g.Key.Level, Classes = g.Count(), Booked = g.Sum(s => s.Booked),
                               Attended = g.Sum(s => s.Attended), NoShow = g.Sum(s => s.NoShow) })
            .OrderByDescending(x => x.Attended);
        var sql = q.ToQueryString();
        var rows = q.ToList().Select(x => new AttendanceRow(x.Activity, x.Level.Ua(), x.Classes, x.Booked, x.Attended, x.NoShow,
            x.Attended + x.NoShow == 0 ? 0 : Math.Round(100m * x.Attended / (x.Attended + x.NoShow), 1),
            Math.Round((decimal)x.Attended / x.Classes, 1))).ToList();
        var att = rows.Sum(r => r.Attended); var no = rows.Sum(r => r.NoShow);
        return (rows.ToDataTable(), sql, att + no == 0 ? null : $"Усього відвідувань: {att}, неявок: {no}; загальна відвідуваність {100.0 * att / (att + no):0.0} %.");
    }

    // ---------------------------------------------------------------- 8
    public sealed record InactiveRow(
        [property: DisplayName("Клієнт")] string Member, [property: DisplayName("Телефон")] string Phone,
        [property: DisplayName("E-mail")] string? Email, [property: DisplayName("Чинний абонемент")] string Membership,
        [property: DisplayName("Останнє відвідування")] DateTime? LastVisit, [property: DisplayName("Зареєстрований")] DateOnly Registered);

    private (DataTable, string, string?) Inactive(SportClubContext ctx, ReportArgs a)
    {
        var from = a.Date("from"); var to = a.Date("to"); CheckPeriod(from, to);
        var f = from.Start(); var t = to.NextDay();
        var today = Clock.Today; var active = Q.ActiveOn(today);
        var q = ctx.Members.Where(m => !ctx.Bookings.Any(b => b.MemberId == m.MemberId && b.Status != BookingStatus.Cancelled
                                                              && b.Schedule.StartTime >= f && b.Schedule.StartTime < t));
        if (a.Bool("onlyActive")) q = q.Where(m => m.Memberships.AsQueryable().Any(active));
        var p = q.OrderBy(m => m.LastName).ThenBy(m => m.FirstName)
            .Select(m => new
            {
                m.LastName, m.FirstName, m.Phone, m.Email, m.RegistrationDate,
                Type = m.Memberships.AsQueryable().Where(active).Select(ms => ms.Type.Name).FirstOrDefault(),
                LastVisit = m.Bookings.Where(b => b.Status == BookingStatus.Attended).Max(b => (DateTime?)b.Schedule.StartTime),
            });
        var sql = p.ToQueryString();
        var rows = p.ToList().Select(x => new InactiveRow($"{x.LastName} {x.FirstName}", x.Phone, x.Email, x.Type ?? "—", x.LastVisit, x.RegistrationDate)).ToList();
        return (rows.ToDataTable(), sql, $"Клієнтів без записів з {from:dd.MM.yyyy} по {to:dd.MM.yyyy}: {rows.Count}.");
    }

    // ---------------------------------------------------------------- 9 (зведена)
    private static (DataTable, string, string?) Halls(SportClubContext ctx, ReportArgs a)
    {
        var from = a.Date("from"); var to = a.Date("to"); CheckPeriod(from, to);
        var f = from.Start(); var t = to.NextDay();
        var q = ctx.ScheduleDetails.Where(s => s.StartTime >= f && s.StartTime < t)
            .GroupBy(s => new { s.Hall, Day = s.StartTime.Date })
            .Select(g => new { g.Key.Hall, g.Key.Day, Minutes = g.Sum(s => s.DurationMin), Classes = g.Count() })
            .OrderBy(x => x.Hall);
        var sql = q.ToQueryString();
        var data = q.ToList();
        DayOfWeek[] order = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday];
        var table = new DataTable();
        table.Columns.Add("Зал", typeof(string));
        foreach (var d in order) table.Columns.Add(Labels.DayShort(d), typeof(decimal));
        table.Columns.Add("Разом, год", typeof(decimal));
        table.Columns.Add("Занять", typeof(int));
        foreach (var h in data.GroupBy(x => x.Hall))
        {
            var row = table.NewRow();
            row[0] = h.Key;
            foreach (var d in order) row[Labels.DayShort(d)] = Math.Round(h.Where(x => x.Day.DayOfWeek == d).Sum(x => x.Minutes) / 60m, 1);
            row["Разом, год"] = Math.Round(h.Sum(x => x.Minutes) / 60m, 1);
            row["Занять"] = h.Sum(x => x.Classes);
            table.Rows.Add(row);
        }
        var total = table.NewRow();
        total[0] = "УСЬОГО";
        foreach (var d in order) total[Labels.DayShort(d)] = Math.Round(data.Where(x => x.Day.DayOfWeek == d).Sum(x => x.Minutes) / 60m, 1);
        total["Разом, год"] = Math.Round(data.Sum(x => x.Minutes) / 60m, 1);
        total["Занять"] = data.Sum(x => x.Classes);
        table.Rows.Add(total);
        return (table, sql, $"Залів: {table.Rows.Count - 1}; сумарно {data.Sum(x => x.Minutes) / 60m:0.#} год занять.");
    }

    // ---------------------------------------------------------------- 10 (зведена)
    private (DataTable, string, string?) Demography(SportClubContext ctx, ReportArgs a)
    {
        var today = Clock.Today; var active = Q.ActiveOn(today);
        var members = ctx.Members.AsQueryable();
        if (a.Bool("onlyActive")) members = members.Where(m => m.Memberships.AsQueryable().Any(active));
        var q = members
            .Select(m => new
            {
                m.Gender,
                Age = EF.Functions.DateDiffYear(m.BirthDate, today)
                      - (m.BirthDate.Month > today.Month || (m.BirthDate.Month == today.Month && m.BirthDate.Day > today.Day) ? 1 : 0),
            })
            .Select(x => new
            {
                x.Gender,
                Group = x.Age < 18 ? "14–17" : x.Age < 25 ? "18–24" : x.Age < 35 ? "25–34" : x.Age < 45 ? "35–44" : x.Age < 55 ? "45–54" : "55+",
            })
            .GroupBy(x => new { x.Group, x.Gender })
            .Select(g => new { g.Key.Group, g.Key.Gender, Count = g.Count() })
            .OrderBy(x => x.Group);
        var sql = q.ToQueryString();
        var data = q.ToList();
        var total = data.Sum(x => x.Count);
        var table = new DataTable();
        table.Columns.Add("Вікова група", typeof(string));
        table.Columns.Add("Чоловіки", typeof(int));
        table.Columns.Add("Жінки", typeof(int));
        table.Columns.Add("Разом", typeof(int));
        table.Columns.Add("Частка, %", typeof(decimal));
        foreach (var g in data.GroupBy(x => x.Group).OrderBy(g => g.Key))
        {
            var m = g.Where(x => x.Gender == Gender.M).Sum(x => x.Count);
            var w = g.Where(x => x.Gender == Gender.F).Sum(x => x.Count);
            table.Rows.Add(g.Key, m, w, m + w, total == 0 ? 0 : Math.Round(100m * (m + w) / total, 1));
        }
        table.Rows.Add("УСЬОГО", data.Where(x => x.Gender == Gender.M).Sum(x => x.Count), data.Where(x => x.Gender == Gender.F).Sum(x => x.Count), total, total == 0 ? 0 : 100m);
        return (table, sql, $"Клієнтів у вибірці: {total}.");
    }
}
