using Microsoft.EntityFrameworkCore;
using SportClub.Data;
using SportClub.Data.Entities;

namespace SportClub.Core.Services;

// Розклад занять і бронювання (записи клієнтів на заняття, облік відвідувань).

/// <summary>Розклад групових занять.</summary>
public sealed class ScheduleService(SportClubDb db, IClock clock) : ServiceBase(db, clock)
{
    public static readonly TimeOnly Opens = new(6, 0), LastStart = new(22, 0), Closes = new(23, 0);

    /// <summary>Розширений пошук за представленням vw_ScheduleDetails.</summary>
    public List<ScheduleRow> Search(ScheduleFilter f)
    {
        using var ctx = Db.Create();
        return BuildQuery(ctx, f).ToList().Select(s => new ScheduleRow(s.ScheduleId, DateOnly.FromDateTime(s.StartTime),
            Labels.DayShort(s.StartTime.DayOfWeek), $"{s.StartTime:HH:mm}–{s.EndTime:HH:mm}", s.Activity, s.Level.Ua(),
            s.Trainer, s.Hall, s.MaxParticipants, s.Booked, s.FreePlaces)).ToList();
    }

    public string SearchSql(ScheduleFilter f)
    {
        using var ctx = Db.Create();
        return BuildQuery(ctx, f).ToQueryString();
    }

    private static IQueryable<ScheduleDetailsView> BuildQuery(SportClubContext ctx, ScheduleFilter f)
    {
        var q = ctx.ScheduleDetails.AsNoTracking();
        if (f.From is { } from) { var d = from.Start(); q = q.Where(s => s.StartTime >= d); }
        if (f.To is { } to) { var d = to.NextDay(); q = q.Where(s => s.StartTime < d); }
        if (f.TrainerId is { } t) q = q.Where(s => s.TrainerId == t);
        if (f.HallId is { } h) q = q.Where(s => s.HallId == h);
        if (f.ActivityId is { } a) q = q.Where(s => s.ActivityId == a);
        if (f.Level is { } l) q = q.Where(s => s.Level == l);
        if (f.OnlyWithFreePlaces) q = q.Where(s => s.FreePlaces > 0);
        return q.OrderBy(s => s.StartTime).ThenBy(s => s.Hall);
    }

    public ScheduleEntry? Get(int id)
    {
        using var ctx = Db.Create();
        return ctx.Schedule.AsNoTracking().FirstOrDefault(s => s.ScheduleId == id);
    }

    public int BookedCount(int scheduleId)
    {
        using var ctx = Db.Create();
        return ctx.Bookings.Count(b => b.ScheduleId == scheduleId && b.Status != BookingStatus.Cancelled);
    }

    /// <summary>Майбутні заняття — для форми бронювання (заповнені позначено, запис на них відхилить сервіс).</summary>
    public List<LookupItem> LookupUpcoming(int days = 31, int? includeId = null)
    {
        using var ctx = Db.Create();
        var now = Clock.Now; var to = now.AddDays(days);
        return ctx.ScheduleDetails.AsNoTracking()
            .Where(s => (s.StartTime > now && s.StartTime < to) || s.ScheduleId == includeId)
            .OrderBy(s => s.StartTime).ToList()
            .Select(s => new LookupItem(s.ScheduleId,
                $"{Labels.DayShort(s.StartTime.DayOfWeek)} {s.StartTime:dd.MM HH:mm} {s.Activity} — {s.Trainer}, {s.Hall} " + (s.FreePlaces > 0 ? $"(вільно {s.FreePlaces} з {s.MaxParticipants})" : "(місць немає)")))
            .ToList();
    }

    public int Create(ScheduleEntry s)
    {
        using var ctx = Db.Create();
        Validate(ctx, s, null);
        s.ScheduleId = 0;
        ctx.Schedule.Add(s);
        Save(ctx);
        return s.ScheduleId;
    }

    public void Update(ScheduleEntry s)
    {
        using var ctx = Db.Create();
        var e = ctx.Schedule.Find(s.ScheduleId) ?? throw new BusinessRuleException("Заняття не знайдено.");
        Validate(ctx, s, e);
        ctx.Entry(e).CurrentValues.SetValues(s);
        Save(ctx);
    }

    /// <summary>Видалення заняття. Майбутнє заняття видаляється разом із записами (ON DELETE CASCADE),
    /// заняття, яке вже відбулося, видаляти не можна — це історія відвідувань.</summary>
    public void Delete(int id)
    {
        using var ctx = Db.Create();
        var e = ctx.Schedule.Find(id) ?? throw new BusinessRuleException("Заняття не знайдено.");
        if (e.StartTime <= Clock.Now && ctx.Bookings.Any(b => b.ScheduleId == id && b.Status != BookingStatus.Cancelled))
            throw new BusinessRuleException("Заняття вже відбулося і має записи про відвідування — видалити його не можна (це історія відвідувань).");
        ctx.Schedule.Remove(e);
        Save(ctx);
    }

    private void Validate(SportClubContext ctx, ScheduleEntry s, ScheduleEntry? old)
    {
        var now = Clock.Now;
        var c = new Check();
        var activity = ctx.Activities.AsNoTracking().FirstOrDefault(a => a.ActivityId == s.ActivityId);
        var trainer = ctx.Trainers.AsNoTracking().FirstOrDefault(t => t.TrainerId == s.TrainerId);
        var hall = ctx.Halls.AsNoTracking().FirstOrDefault(h => h.HallId == s.HallId);
        if (activity is null) c.Add(nameof(s.ActivityId), "Оберіть вид заняття.");
        if (trainer is null) c.Add(nameof(s.TrainerId), "Оберіть тренера.");
        else if (!trainer.IsActive) c.Add(nameof(s.TrainerId), $"Тренер {trainer.LastName} {trainer.FirstName} не працює в клубі.");
        if (hall is null) c.Add(nameof(s.HallId), "Оберіть зал.");

        if (old is not null && old.StartTime <= now)
            throw new BusinessRuleException("Заняття вже розпочалося або відбулося — змінювати його не можна.");
        var time = TimeOnly.FromDateTime(s.StartTime);
        if (s.StartTime <= now) c.Add(nameof(s.StartTime), "Заняття можна запланувати лише на майбутній час.");
        else if (time < Opens || time > LastStart) c.Add(nameof(s.StartTime), "Заняття має починатися з 06:00 до 22:00.");
        if (s.DurationMin is < 30 or > 180) c.Add(nameof(s.DurationMin), "Тривалість заняття — від 30 до 180 хвилин.");
        else if (s.StartTime.AddMinutes(s.DurationMin) > s.StartTime.Date.Add(Closes.ToTimeSpan()))
            c.Add(nameof(s.DurationMin), "Заняття має завершитися до 23:00 (закриття клубу).");
        if (s.MaxParticipants < 1) c.Add(nameof(s.MaxParticipants), "Ліміт учасників — щонайменше 1.");
        else if (hall is not null && s.MaxParticipants > hall.Capacity)
            c.Add(nameof(s.MaxParticipants), $"Ліміт учасників перевищує місткість залу «{hall.Name}» ({hall.Capacity}).");
        if (old is not null)
        {
            var booked = ctx.Bookings.Count(b => b.ScheduleId == s.ScheduleId && b.Status != BookingStatus.Cancelled);
            if (s.MaxParticipants < booked) c.Add(nameof(s.MaxParticipants), $"На заняття вже записано {booked} клієнтів — ліміт не може бути меншим.");
        }
        if (!c.HasErrors)
        {
            var start = s.StartTime; var end = s.StartTime.AddMinutes(s.DurationMin);
            var dayStart = start.Date; var dayEnd = start.Date.AddDays(1);
            var sameDay = ctx.Schedule.AsNoTracking()
                .Where(x => x.ScheduleId != s.ScheduleId && x.StartTime >= dayStart && x.StartTime < dayEnd && (x.HallId == s.HallId || x.TrainerId == s.TrainerId))
                .Select(x => new { x.HallId, x.TrainerId, x.StartTime, x.DurationMin, Activity = x.Activity.Name }).ToList();
            var conflict = sameDay.Where(x => x.StartTime < end && start < x.StartTime.AddMinutes(x.DurationMin)).ToList();
            if (conflict.FirstOrDefault(x => x.HallId == s.HallId) is { } h)
                c.Add(nameof(s.HallId), $"Зал зайнятий: «{h.Activity}» {h.StartTime:HH:mm}–{h.StartTime.AddMinutes(h.DurationMin):HH:mm}.");
            if (conflict.FirstOrDefault(x => x.TrainerId == s.TrainerId) is { } t)
                c.Add(nameof(s.TrainerId), $"Тренер у цей час веде «{t.Activity}» {t.StartTime:HH:mm}–{t.StartTime.AddMinutes(t.DurationMin):HH:mm}.");
        }
        c.ThrowIfAny();
    }
}

/// <summary>Записи на заняття й облік відвідувань.</summary>
public sealed class BookingService(SportClubDb db, IClock clock) : ServiceBase(db, clock)
{
    public List<BookingRow> Search(BookingFilter f)
    {
        using var ctx = Db.Create();
        var q = ctx.Bookings.AsNoTracking();
        if (f.From is { } from) { var d = from.Start(); q = q.Where(b => b.Schedule.StartTime >= d); }
        if (f.To is { } to) { var d = to.NextDay(); q = q.Where(b => b.Schedule.StartTime < d); }
        if (f.ActivityId is { } a) q = q.Where(b => b.Schedule.ActivityId == a);
        if (f.Status is { } st) q = q.Where(b => b.Status == st);
        foreach (var w in Words(f.Member))
            q = q.Where(b => b.Member.LastName.Contains(w) || b.Member.FirstName.Contains(w) || b.Member.Phone.Contains(w));
        return q.OrderByDescending(b => b.Schedule.StartTime).ThenBy(b => b.Member.LastName)
            .Select(b => new
            {
                b.BookingId, b.Schedule.StartTime, Activity = b.Schedule.Activity.Name, TL = b.Schedule.Trainer.LastName, TF = b.Schedule.Trainer.FirstName,
                Hall = b.Schedule.Hall.Name, b.Member.LastName, b.Member.FirstName, b.Member.Phone, b.Status, b.BookedAt,
            }).ToList()
            .Select(b => new BookingRow(b.BookingId, b.StartTime, b.Activity, $"{b.TL} {b.TF}", b.Hall, $"{b.LastName} {b.FirstName}",
                b.Phone, b.Status.Ua(), b.BookedAt)).ToList();
    }

    public Booking? Get(int id)
    {
        using var ctx = Db.Create();
        return ctx.Bookings.AsNoTracking().FirstOrDefault(b => b.BookingId == id);
    }

    public int Create(Booking b)
    {
        using var ctx = Db.Create();
        b.BookingId = 0;
        b.BookedAt = Clock.Now;
        Validate(ctx, b, null);
        ctx.Bookings.Add(b);
        Save(ctx);
        return b.BookingId;
    }

    public void Update(Booking b)
    {
        using var ctx = Db.Create();
        var e = ctx.Bookings.Find(b.BookingId) ?? throw new BusinessRuleException("Запис не знайдено.");
        b.BookedAt = e.BookedAt;
        Validate(ctx, b, e);
        ctx.Entry(e).CurrentValues.SetValues(b);
        Save(ctx);
    }

    /// <summary>Швидка зміна статусу (відмітка відвідування, скасування).</summary>
    public void SetStatus(int bookingId, BookingStatus status)
    {
        var b = Get(bookingId) ?? throw new BusinessRuleException("Запис не знайдено.");
        b.Status = status;
        Update(b);
    }

    public void Delete(int id)
    {
        using var ctx = Db.Create();
        var e = ctx.Bookings.Include(x => x.Schedule).FirstOrDefault(x => x.BookingId == id)
                ?? throw new BusinessRuleException("Запис не знайдено.");
        if (e.Schedule.StartTime <= Clock.Now)
            throw new BusinessRuleException("Заняття вже відбулося — запис є частиною історії відвідувань і не видаляється. Змініть статус, якщо його внесено помилково.");
        ctx.Bookings.Remove(e);
        Save(ctx);
    }

    private void Validate(SportClubContext ctx, Booking b, Booking? old)
    {
        var now = Clock.Now;
        var c = new Check();
        var cls = ctx.ScheduleDetails.AsNoTracking().FirstOrDefault(s => s.ScheduleId == b.ScheduleId);
        var member = ctx.Members.AsNoTracking().FirstOrDefault(m => m.MemberId == b.MemberId);
        if (cls is null) c.Add(nameof(b.ScheduleId), "Оберіть заняття.");
        if (member is null) c.Add(nameof(b.MemberId), "Оберіть клієнта.");
        if (!Enum.IsDefined(b.Status)) c.Add(nameof(b.Status), "Оберіть статус.");
        if (c.HasErrors) c.ThrowIfAny();

        var started = cls!.StartTime <= now;
        var changedClassOrMember = old is null || old.ScheduleId != b.ScheduleId || old.MemberId != b.MemberId;
        if (changedClassOrMember && started)
            c.Add(nameof(b.ScheduleId), "Записатися можна лише на заняття, яке ще не розпочалося.");
        if (b.Status is BookingStatus.Attended or BookingStatus.NoShow && !started)
            c.Add(nameof(b.Status), "Відмітити відвідування можна лише після початку заняття.");
        if (old is not null && old.Status != BookingStatus.Cancelled && b.Status == BookingStatus.Cancelled && started)
            c.Add(nameof(b.Status), "Заняття вже розпочалося — скасувати запис не можна. Якщо клієнт не прийшов, позначте «Не прийшов».");
        if (old is not null && old.Status == BookingStatus.Cancelled && b.Status != BookingStatus.Cancelled && started)
            c.Add(nameof(b.Status), "Скасований запис на заняття, що вже відбулося, відновити не можна.");

        var activates = b.Status != BookingStatus.Cancelled && (changedClassOrMember || old!.Status == BookingStatus.Cancelled);
        if (!c.HasErrors && activates)
        {
            if (ctx.Bookings.Any(x => x.ScheduleId == b.ScheduleId && x.MemberId == b.MemberId && x.BookingId != b.BookingId))
                c.Add(nameof(b.MemberId), "Клієнт уже записаний на це заняття.");
            var booked = ctx.Bookings.Count(x => x.ScheduleId == b.ScheduleId && x.Status != BookingStatus.Cancelled && x.BookingId != b.BookingId);
            if (booked >= cls.MaxParticipants)
                c.Add(nameof(b.ScheduleId), $"На заняття немає вільних місць (записано {booked} з {cls.MaxParticipants}).");
            var day = DateOnly.FromDateTime(cls.StartTime);
            var ms = ctx.Memberships.AsNoTracking().Where(x => x.MemberId == b.MemberId).Where(Q.ActiveOn(day))
                .Select(x => new { x.StartDate, x.EndDate, x.Type.Name, x.Type.VisitsLimit }).FirstOrDefault();
            if (ms is null)
            {
                var frozen = ctx.Memberships.Any(x => x.MemberId == b.MemberId && x.Status == MembershipStatus.Active && x.StartDate <= day && x.EndDate >= day);
                c.Add(nameof(b.MemberId), frozen
                    ? $"Абонемент клієнта заморожений на {day:dd.MM.yyyy}."
                    : $"Клієнт не має чинного абонемента на {day:dd.MM.yyyy}.");
            }
            else if (ms.VisitsLimit is { } limit)
            {
                var from = ms.StartDate.Start(); var to = ms.EndDate.NextDay();
                var used = ctx.Bookings.Count(x => x.MemberId == b.MemberId && x.Status != BookingStatus.Cancelled && x.BookingId != b.BookingId
                                                   && x.Schedule.StartTime >= from && x.Schedule.StartTime < to);
                if (used >= limit)
                    c.Add(nameof(b.MemberId), $"Вичерпано ліміт відвідувань абонемента «{ms.Name}» ({used} з {limit}).");
            }
        }
        c.ThrowIfAny();
    }
}
