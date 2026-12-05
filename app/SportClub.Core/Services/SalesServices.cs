using Microsoft.EntityFrameworkCore;
using SportClub.Data;
using SportClub.Data.Entities;

namespace SportClub.Core.Services;

// Продаж абонементів, заморожування й оплати.

/// <summary>Абонементи клієнтів.</summary>
public sealed class MembershipService(SportClubDb db, IClock clock) : ServiceBase(db, clock)
{
    public List<MembershipRow> Search(MembershipFilter f)
    {
        using var ctx = Db.Create();
        return BuildQuery(ctx, f).ToList().Select(x => new MembershipRow(
            x.Id, x.Member, x.Phone, x.Type, x.StartDate, x.EndDate, x.Price, x.Paid,
            x.State == (int)MembershipState.Cancelled ? 0 : x.Price - x.Paid,   // за скасованим абонементом боргу немає
            x.VisitsLimit is null ? $"{x.Visits} / ∞" : $"{x.Visits} / {x.VisitsLimit}", x.FreezeDays, ((MembershipState)x.State).Ua())).ToList();
    }

    public string SearchSql(MembershipFilter f)
    {
        using var ctx = Db.Create();
        return BuildQuery(ctx, f).ToQueryString();
    }

    private IQueryable<MembershipProjection> BuildQuery(SportClubContext ctx, MembershipFilter f)
    {
        var today = Clock.Today;
        var q = ctx.Memberships.AsNoTracking();
        foreach (var w in Words(f.Member))
            q = q.Where(ms => ms.Member.LastName.Contains(w) || ms.Member.FirstName.Contains(w) || ms.Member.Phone.Contains(w));
        if (f.TypeId is { } tid) q = q.Where(ms => ms.TypeId == tid);
        q = f.State switch
        {
            MembershipState.Cancelled => q.Where(ms => ms.Status == MembershipStatus.Cancelled),
            MembershipState.Pending => q.Where(ms => ms.Status == MembershipStatus.Active && ms.StartDate > today),
            MembershipState.Finished => q.Where(ms => ms.Status == MembershipStatus.Active && ms.EndDate < today),
            MembershipState.Frozen => q.Where(ms => ms.Status == MembershipStatus.Active && ms.StartDate <= today && ms.EndDate >= today
                                                   && ms.Freezes.Any(fz => fz.StartDate <= today && fz.EndDate >= today)),
            MembershipState.Active => q.Where(Q.ActiveOn(today)),
            _ => q,
        };
        if (f.OnlyWithDebt) q = q.Where(ms => ms.Status == MembershipStatus.Active && ms.Payments.Sum(p => p.Amount) < ms.Price);

        return q.OrderByDescending(ms => ms.StartDate).ThenBy(ms => ms.Member.LastName)
            .Select(ms => new MembershipProjection
            {
                Id = ms.MembershipId,
                Member = ms.Member.LastName + " " + ms.Member.FirstName,
                Phone = ms.Member.Phone,
                Type = ms.Type.Name,
                StartDate = ms.StartDate,
                EndDate = ms.EndDate,
                Price = ms.Price,
                Paid = ms.Payments.Sum(p => p.Amount),
                VisitsLimit = ms.Type.VisitsLimit,
                Visits = ctx.Bookings.Count(b => b.MemberId == ms.MemberId && b.Status != BookingStatus.Cancelled
                                                 && DateOnly.FromDateTime(b.Schedule.StartTime) >= ms.StartDate
                                                 && DateOnly.FromDateTime(b.Schedule.StartTime) <= ms.EndDate),
                FreezeDays = ms.Freezes.Sum(fz => EF.Functions.DateDiffDay(fz.StartDate, fz.EndDate) + 1),
                State = ms.Status == MembershipStatus.Cancelled ? (int)MembershipState.Cancelled
                      : today < ms.StartDate ? (int)MembershipState.Pending
                      : today > ms.EndDate ? (int)MembershipState.Finished
                      : ms.Freezes.Any(fz => fz.StartDate <= today && fz.EndDate >= today) ? (int)MembershipState.Frozen
                      : (int)MembershipState.Active,
            });
    }

    private sealed class MembershipProjection
    {
        public int Id { get; init; }
        public string Member { get; init; } = "";
        public string Phone { get; init; } = "";
        public string Type { get; init; } = "";
        public DateOnly StartDate { get; init; }
        public DateOnly EndDate { get; init; }
        public decimal Price { get; init; }
        public decimal Paid { get; init; }
        public int? VisitsLimit { get; init; }
        public int Visits { get; init; }
        public int FreezeDays { get; init; }
        public int State { get; init; }
    }

    public Membership? Get(int id)
    {
        using var ctx = Db.Create();
        return ctx.Memberships.AsNoTracking().FirstOrDefault(m => m.MembershipId == id);
    }

    /// <summary>Абонементи для випадних списків (оплата, заморожування).</summary>
    public List<LookupItem> Lookup(bool onlyNotFinished)
    {
        using var ctx = Db.Create();
        var today = Clock.Today;
        return ctx.Memberships.AsNoTracking()
            .Where(ms => ms.Status == MembershipStatus.Active && (!onlyNotFinished || ms.EndDate >= today))
            .OrderBy(ms => ms.Member.LastName).ThenBy(ms => ms.StartDate)
            .Select(ms => new { ms.MembershipId, ms.Member.LastName, ms.Member.FirstName, Type = ms.Type.Name, ms.StartDate, ms.EndDate, ms.Price, Paid = ms.Payments.Sum(p => p.Amount) })
            .ToList()
            .Select(x => new LookupItem(x.MembershipId,
                $"{x.LastName} {x.FirstName} — {x.Type} ({x.StartDate:dd.MM.yyyy}–{x.EndDate:dd.MM.yyyy})" +
                (x.Price > x.Paid ? $", борг {x.Price - x.Paid:N2}" : ""))).ToList();
    }

    /// <summary>Дата закінчення за замовчуванням: початок + тривалість типу − 1 день.</summary>
    public static DateOnly DefaultEnd(MembershipType t, DateOnly start) => start.AddDays(t.DurationDays - 1);

    public int Create(Membership m)
    {
        using var ctx = Db.Create();
        Validate(ctx, m, isNew: true, old: null);
        m.MembershipId = 0;
        m.CreatedAt = Clock.Now;
        ctx.Memberships.Add(m);
        Save(ctx);
        return m.MembershipId;
    }

    public void Update(Membership m)
    {
        using var ctx = Db.Create();
        var e = ctx.Memberships.Find(m.MembershipId) ?? throw new BusinessRuleException("Абонемент не знайдено.");
        Validate(ctx, m, isNew: false, old: e);
        m.CreatedAt = e.CreatedAt;
        ctx.Entry(e).CurrentValues.SetValues(m);
        Save(ctx);
    }

    public void Delete(int id) => DeleteById<Membership>(id, ctx =>
    {
        var x = ctx.Memberships.Where(ms => ms.MembershipId == id)
            .Select(ms => new { N = ms.Payments.Count, S = ms.Payments.Sum(p => p.Amount) }).First();
        return $"Неможливо видалити абонемент: за ним зареєстровано {x.N} оплат(и) на суму {x.S:N2} грн. " +
               "Замість видалення змініть статус абонемента на «Скасований».";
    });

    private void Validate(SportClubContext ctx, Membership m, bool isNew, Membership? old)
    {
        var today = Clock.Today;
        var c = new Check();
        var member = ctx.Members.AsNoTracking().FirstOrDefault(x => x.MemberId == m.MemberId);
        var type = ctx.MembershipTypes.AsNoTracking().FirstOrDefault(x => x.TypeId == m.TypeId);
        if (member is null) c.Add(nameof(m.MemberId), "Оберіть клієнта.");
        if (type is null) c.Add(nameof(m.TypeId), "Оберіть тип абонемента.");
        else if (isNew && !type.IsActive) c.Add(nameof(m.TypeId), $"Тип «{type.Name}» знято з продажу.");
        if (m.EndDate <= m.StartDate) c.Add(nameof(m.EndDate), "Дата закінчення має бути пізнішою за дату початку.");
        else if (m.EndDate.DayNumber - m.StartDate.DayNumber > 800) c.Add(nameof(m.EndDate), "Абонемент не може діяти довше ніж 800 днів.");
        if (isNew && m.StartDate < today.AddDays(-30)) c.Add(nameof(m.StartDate), "Абонемент можна оформити не раніше ніж за 30 днів до сьогодні.");
        if (member is not null && m.StartDate < member.RegistrationDate) c.Add(nameof(m.StartDate), $"Дата початку раніша за дату реєстрації клієнта ({member.RegistrationDate:dd.MM.yyyy}).");
        c.Range(nameof(m.Price), m.Price, 0, 100000, "Ціна");
        if (!Enum.IsDefined(m.Status)) c.Add(nameof(m.Status), "Оберіть статус.");
        if (!c.HasErrors && m.Status == MembershipStatus.Active)
        {
            var overlap = ctx.Memberships.AsNoTracking()
                .Where(x => x.MemberId == m.MemberId && x.MembershipId != m.MembershipId && x.Status == MembershipStatus.Active
                            && x.StartDate <= m.EndDate && m.StartDate <= x.EndDate)
                .Select(x => new { x.Type.Name, x.StartDate, x.EndDate }).FirstOrDefault();
            if (overlap is not null)
                c.Add(nameof(m.StartDate), $"Період перетинається з абонементом «{overlap.Name}» ({overlap.StartDate:dd.MM.yyyy}–{overlap.EndDate:dd.MM.yyyy}).");
        }
        if (!c.HasErrors && old is not null) ValidateChange(ctx, m, old, c);
        c.ThrowIfAny();
    }

    /// <summary>Зміна наявного абонемента не повинна ламати пов'язані оплати, заморожування й записи на заняття.</summary>
    private void ValidateChange(SportClubContext ctx, Membership m, Membership old, Check c)
    {
        if (m.MemberId != old.MemberId)
        {
            c.Add(nameof(m.MemberId), "Клієнта в оформленому абонементі змінювати не можна.");
            return;
        }
        var paid = ctx.Payments.Where(p => p.MembershipId == m.MembershipId).Sum(p => (decimal?)p.Amount) ?? 0m;
        if (m.Price < paid) c.Add(nameof(m.Price), $"Ціна не може бути меншою за вже сплачену суму ({paid:N2} грн).");
        if (ctx.MembershipFreezes.Any(f => f.MembershipId == m.MembershipId && (f.StartDate < m.StartDate || f.EndDate > m.EndDate)))
            c.Add(nameof(m.EndDate), "Період абонемента має охоплювати всі його заморожування.");
        // Майбутні записи на заняття, які після зміни залишаться без абонемента
        var now = Clock.Now;
        var from = old.StartDate.Start(); var to = old.EndDate.NextDay();
        var newFrom = m.StartDate.Start(); var newTo = m.EndDate.NextDay();
        var cancelled = m.Status == MembershipStatus.Cancelled;
        var orphaned = ctx.Bookings.Count(b => b.MemberId == m.MemberId && b.Status != BookingStatus.Cancelled
                                               && b.Schedule.StartTime >= now && b.Schedule.StartTime >= from && b.Schedule.StartTime < to
                                               && (cancelled || b.Schedule.StartTime < newFrom || b.Schedule.StartTime >= newTo));
        if (orphaned > 0)
            c.Add(cancelled ? nameof(m.Status) : nameof(m.EndDate),
                  $"У клієнта {orphaned} майбутній(іх) запис(ів) на заняття, які залишаться без абонемента — спершу скасуйте їх.");
    }
}

/// <summary>Заморожування абонементів.</summary>
public sealed class FreezeService(SportClubDb db, IClock clock) : ServiceBase(db, clock)
{
    public const int MaxDays = 30;

    public List<FreezeRow> Search(FreezeFilter f)
    {
        using var ctx = Db.Create();
        var today = Clock.Today;
        var q = ctx.MembershipFreezes.AsNoTracking();
        foreach (var w in Words(f.Member))
            q = q.Where(x => x.Membership.Member.LastName.Contains(w) || x.Membership.Member.FirstName.Contains(w));
        if (f.OnlyCurrentAndFuture) q = q.Where(x => x.EndDate >= today);
        return q.OrderByDescending(x => x.StartDate)
            .Select(x => new
            {
                x.FreezeId, x.Membership.Member.LastName, x.Membership.Member.FirstName, Type = x.Membership.Type.Name,
                MsStart = x.Membership.StartDate, MsEnd = x.Membership.EndDate, x.StartDate, x.EndDate, x.Reason,
            }).ToList()
            .Select(x => new FreezeRow(x.FreezeId, $"{x.LastName} {x.FirstName}", $"{x.Type} ({x.MsStart:dd.MM.yyyy}–{x.MsEnd:dd.MM.yyyy})",
                x.StartDate, x.EndDate, x.EndDate.DayNumber - x.StartDate.DayNumber + 1, x.Reason)).ToList();
    }

    public MembershipFreeze? Get(int id)
    {
        using var ctx = Db.Create();
        return ctx.MembershipFreezes.AsNoTracking().FirstOrDefault(x => x.FreezeId == id);
    }

    /// <summary>
    /// Заморожування виконує збережена процедура usp_FreezeMembership: в одній транзакції додає період
    /// і продовжує дію абонемента на кількість днів заморожування.
    /// </summary>
    public int Create(MembershipFreeze f)
    {
        f.Reason = Rules.Clean(f.Reason);
        using var ctx = Db.Create();
        Validate(ctx, f, isNew: true);
        try
        {
            ctx.Database.ExecuteSql($"EXEC dbo.usp_FreezeMembership @MembershipId = {f.MembershipId}, @StartDate = {f.StartDate}, @EndDate = {f.EndDate}, @Reason = {f.Reason}");
        }
        catch (Exception ex) { throw DbErrors.Translate(ex); }
        return ctx.MembershipFreezes.Where(x => x.MembershipId == f.MembershipId && x.StartDate == f.StartDate).Select(x => x.FreezeId).First();
    }

    /// <summary>Зміна періоду: дата закінчення абонемента коригується на різницю днів (в одній транзакції).</summary>
    public void Update(MembershipFreeze f)
    {
        f.Reason = Rules.Clean(f.Reason);
        using var ctx = Db.Create();
        var e = ctx.MembershipFreezes.Find(f.FreezeId) ?? throw new BusinessRuleException("Заморожування не знайдено.");
        if (e.MembershipId != f.MembershipId) throw new ValidationException(nameof(f.MembershipId), "Абонемент заморожування змінювати не можна — видаліть запис і створіть новий.");
        Validate(ctx, f, isNew: false, oldEntity: e);
        var delta = (f.EndDate.DayNumber - f.StartDate.DayNumber) - (e.EndDate.DayNumber - e.StartDate.DayNumber);
        using var tx = ctx.Database.BeginTransaction();
        var ms = ctx.Memberships.Find(f.MembershipId)!;
        if (delta > 0) { ms.EndDate = ms.EndDate.AddDays(delta); Save(ctx); }
        ctx.Entry(e).CurrentValues.SetValues(f);
        Save(ctx);
        if (delta < 0) { ms.EndDate = ms.EndDate.AddDays(delta); Save(ctx); }
        tx.Commit();
    }

    /// <summary>Видалення (скасування) заморожування: абонемент скорочується на кількість днів.</summary>
    public void Delete(int id)
    {
        using var ctx = Db.Create();
        var e = ctx.MembershipFreezes.Find(id) ?? throw new BusinessRuleException("Заморожування не знайдено.");
        if (e.EndDate < Clock.Today)
            throw new BusinessRuleException("Заморожування, яке вже завершилося, видалити не можна — це історія абонемента.");
        if (e.StartDate <= Clock.Today)
            throw new BusinessRuleException("Заморожування вже триває — щоб завершити його раніше, змініть дату закінчення (абонемент скоротиться лише на невикористані дні).");
        var ms = ctx.Memberships.Find(e.MembershipId)!;
        ms.EndDate = ms.EndDate.AddDays(-(e.EndDate.DayNumber - e.StartDate.DayNumber + 1));
        ctx.MembershipFreezes.Remove(e);
        Save(ctx);
    }

    private void Validate(SportClubContext ctx, MembershipFreeze f, bool isNew, MembershipFreeze? oldEntity = null)
    {
        var today = Clock.Today;
        var c = new Check();
        var ms = ctx.Memberships.AsNoTracking().FirstOrDefault(x => x.MembershipId == f.MembershipId);
        if (ms is null) c.Add(nameof(f.MembershipId), "Оберіть абонемент.");
        else if (ms.Status == MembershipStatus.Cancelled) c.Add(nameof(f.MembershipId), "Скасований абонемент заморозити не можна.");
        var days = f.EndDate.DayNumber - f.StartDate.DayNumber + 1;
        if (f.EndDate < f.StartDate) c.Add(nameof(f.EndDate), "Дата закінчення не може бути раніше за дату початку.");
        else if (days > MaxDays) c.Add(nameof(f.EndDate), $"Одне заморожування — не довше за {MaxDays} днів (зараз {days}).");
        if (oldEntity is not null && oldEntity.EndDate < today)
            c.Add(nameof(f.EndDate), "Заморожування вже завершилося — змінювати його не можна (це історія абонемента).");
        else if ((isNew || oldEntity!.StartDate != f.StartDate) && f.StartDate < today)
            c.Add(nameof(f.StartDate), "Заморозити абонемент можна лише з сьогоднішньої дати або на майбутнє.");
        else if (!isNew && f.EndDate != oldEntity!.EndDate && f.EndDate < today.AddDays(-1))
            c.Add(nameof(f.EndDate), "Завершити заморожування можна не раніше ніж учорашнім днем.");
        c.MaxLength(nameof(f.Reason), f.Reason, 200, "Причина");
        if (!c.HasErrors && ms is not null)
        {
            var oldDays = oldEntity is null ? 0 : oldEntity.EndDate.DayNumber - oldEntity.StartDate.DayNumber + 1;
            var end = ms.EndDate.AddDays(-oldDays);
            if (f.StartDate < ms.StartDate || f.StartDate > end)
                c.Add(nameof(f.StartDate), $"Початок заморожування має бути в межах дії абонемента ({ms.StartDate:dd.MM.yyyy}–{end:dd.MM.yyyy}).");
            var used = ctx.MembershipFreezes.Where(x => x.MembershipId == f.MembershipId && x.FreezeId != f.FreezeId)
                .Select(x => new { x.StartDate, x.EndDate }).ToList();
            if (used.Any(x => x.StartDate <= f.EndDate && f.StartDate <= x.EndDate))
                c.Add(nameof(f.StartDate), "Період перетинається з іншим заморожуванням цього абонемента.");
            var total = used.Sum(x => x.EndDate.DayNumber - x.StartDate.DayNumber + 1) + days;
            if (total > MaxDays) c.Add(nameof(f.EndDate), $"Сумарно абонемент можна заморозити не більше ніж на {MaxDays} днів (вже використано {total - days}).");
            var from = f.StartDate.Start(); var to = f.EndDate.NextDay();
            var bookings = ctx.Bookings.Count(b => b.MemberId == ms.MemberId && b.Status != BookingStatus.Cancelled
                                                    && b.Schedule.StartTime >= from && b.Schedule.StartTime < to);
            if (bookings > 0) c.Add(nameof(f.StartDate), $"На цей період у клієнта {bookings} запис(ів) на заняття — спершу скасуйте їх.");
        }
        c.ThrowIfAny();
    }
}

/// <summary>Оплати абонементів.</summary>
public sealed class PaymentService(SportClubDb db, IClock clock) : ServiceBase(db, clock)
{
    public List<PaymentRow> Search(PaymentFilter f)
    {
        using var ctx = Db.Create();
        var q = ctx.Payments.AsNoTracking();
        if (f.From is { } from) { var d = from.Start(); q = q.Where(p => p.PaymentDate >= d); }
        if (f.To is { } to) { var d = to.NextDay(); q = q.Where(p => p.PaymentDate < d); }
        if (f.Method is { } m) q = q.Where(p => p.Method == m);
        foreach (var w in Words(f.Member))
            q = q.Where(p => p.Membership.Member.LastName.Contains(w) || p.Membership.Member.FirstName.Contains(w));
        return q.OrderByDescending(p => p.PaymentDate)
            .Select(p => new { p.PaymentId, p.PaymentDate, p.Membership.Member.LastName, p.Membership.Member.FirstName, Type = p.Membership.Type.Name, p.Membership.StartDate, p.Amount, p.Method })
            .ToList()
            .Select(p => new PaymentRow(p.PaymentId, p.PaymentDate, $"{p.LastName} {p.FirstName}", $"{p.Type} з {p.StartDate:dd.MM.yyyy}", p.Amount, p.Method.Ua()))
            .ToList();
    }

    public Payment? Get(int id)
    {
        using var ctx = Db.Create();
        return ctx.Payments.AsNoTracking().FirstOrDefault(p => p.PaymentId == id);
    }

    /// <summary>Залишок до сплати за абонементом (без урахування оплати exceptPaymentId).</summary>
    public decimal Remaining(int membershipId, int exceptPaymentId = 0)
    {
        using var ctx = Db.Create();
        var x = ctx.Memberships.Where(ms => ms.MembershipId == membershipId)
            .Select(ms => new { ms.Price, Paid = ms.Payments.Where(p => p.PaymentId != exceptPaymentId).Sum(p => p.Amount) })
            .FirstOrDefault();
        return x is null ? 0 : x.Price - x.Paid;
    }

    public int Create(Payment p)
    {
        using var ctx = Db.Create();
        Validate(ctx, p);
        p.PaymentId = 0;
        ctx.Payments.Add(p);
        Save(ctx);
        return p.PaymentId;
    }

    public void Update(Payment p)
    {
        using var ctx = Db.Create();
        var e = ctx.Payments.Find(p.PaymentId) ?? throw new BusinessRuleException("Оплату не знайдено.");
        Validate(ctx, p);
        ctx.Entry(e).CurrentValues.SetValues(p);
        Save(ctx);
    }

    public void Delete(int id) => DeleteById<Payment>(id, _ => "Оплату неможливо видалити.");

    private void Validate(SportClubContext ctx, Payment p)
    {
        var c = new Check();
        var ms = ctx.Memberships.AsNoTracking().Where(x => x.MembershipId == p.MembershipId)
            .Select(x => new { x.Status, x.Price, x.CreatedAt, Paid = x.Payments.Where(y => y.PaymentId != p.PaymentId).Sum(y => y.Amount) })
            .FirstOrDefault();
        if (ms is null) c.Add(nameof(p.MembershipId), "Оберіть абонемент.");
        else if (ms.Status == MembershipStatus.Cancelled && p.PaymentId == 0) c.Add(nameof(p.MembershipId), "Скасований абонемент оплатити не можна.");
        if (p.Amount <= 0) c.Add(nameof(p.Amount), "Сума оплати має бути більшою за 0.");
        else if (ms is not null && p.Amount > ms.Price - ms.Paid)
            c.Add(nameof(p.Amount), ms.Price - ms.Paid <= 0
                ? "Абонемент уже повністю оплачено."
                : $"Сума перевищує залишок до сплати ({ms.Price - ms.Paid:N2} грн).");
        if (!Enum.IsDefined(p.Method)) c.Add(nameof(p.Method), "Оберіть спосіб оплати.");
        if (p.PaymentDate > Clock.Now.AddMinutes(5)) c.Add(nameof(p.PaymentDate), "Дата оплати не може бути в майбутньому.");
        else if (ms is not null && p.PaymentDate.Date < ms.CreatedAt.Date.AddDays(-30))
            c.Add(nameof(p.PaymentDate), "Дата оплати значно раніша за дату оформлення абонемента.");
        c.ThrowIfAny();
    }
}
