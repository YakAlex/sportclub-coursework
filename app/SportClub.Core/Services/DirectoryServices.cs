using Microsoft.EntityFrameworkCore;
using SportClub.Data;
using SportClub.Data.Entities;

namespace SportClub.Core.Services;

// Сервіси «довідникових» сутностей: клієнти, тренери, зали, види занять, типи абонементів.

/// <summary>Клієнти клубу.</summary>
public sealed class MemberService(SportClubDb db, IClock clock) : ServiceBase(db, clock)
{
    public List<MemberRow> Search(MemberFilter f)
    {
        using var ctx = Db.Create();
        return BuildQuery(ctx, f).ToList().Select(x => new MemberRow(
            x.MemberId, $"{x.LastName} {x.FirstName} {x.MiddleName}".TrimEnd(), x.BirthDate, Rules.Age(x.BirthDate, Clock.Today),
            x.Gender.Ua(), x.Phone, x.Email, x.RegistrationDate, x.Active ?? "—", Math.Max(0, x.Price - x.Paid))).ToList();
    }

    public string SearchSql(MemberFilter f)
    {
        using var ctx = Db.Create();
        return BuildQuery(ctx, f).ToQueryString();
    }

    private IQueryable<MemberProjection> BuildQuery(SportClubContext ctx, MemberFilter f)
    {
        var today = Clock.Today;
        var q = ctx.Members.AsNoTracking();
        foreach (var w in Words(f.Name))
            q = q.Where(m => m.LastName.Contains(w) || m.FirstName.Contains(w) || (m.MiddleName != null && m.MiddleName.Contains(w)));
        var digits = new string((f.Phone ?? "").Where(char.IsDigit).ToArray());
        if (digits.Length > 0) q = q.Where(m => m.Phone.Contains(digits));
        if (f.Gender is { } g) q = q.Where(m => m.Gender == g);
        if (f.AgeFrom is { } a1) { var maxBirth = today.AddYears(-a1); q = q.Where(m => m.BirthDate <= maxBirth); }
        if (f.AgeTo is { } a2) { var minBirth = today.AddYears(-(a2 + 1)).AddDays(1); q = q.Where(m => m.BirthDate >= minBirth); }
        var active = Q.ActiveOn(today);
        q = f.Membership switch
        {
            MemberMembershipFilter.WithActive => q.Where(m => m.Memberships.AsQueryable().Any(active)),
            MemberMembershipFilter.WithoutActive => q.Where(m => !m.Memberships.AsQueryable().Any(active)),
            MemberMembershipFilter.WithDebt => q.Where(m =>
                m.Memberships.Where(ms => ms.Status == MembershipStatus.Active).Sum(ms => ms.Price) >
                m.Memberships.Where(ms => ms.Status == MembershipStatus.Active).SelectMany(ms => ms.Payments).Sum(p => p.Amount)),
            _ => q,
        };
        return q.OrderBy(m => m.LastName).ThenBy(m => m.FirstName)
            .Select(m => new MemberProjection
            {
                MemberId = m.MemberId, LastName = m.LastName, FirstName = m.FirstName, MiddleName = m.MiddleName,
                BirthDate = m.BirthDate, Gender = m.Gender, Phone = m.Phone, Email = m.Email, RegistrationDate = m.RegistrationDate,
                Active = m.Memberships.AsQueryable().Where(active).OrderByDescending(ms => ms.StartDate).Select(ms => ms.Type.Name).FirstOrDefault(),
                Price = m.Memberships.Where(ms => ms.Status == MembershipStatus.Active).Sum(ms => ms.Price),
                Paid = m.Memberships.Where(ms => ms.Status == MembershipStatus.Active).SelectMany(ms => ms.Payments).Sum(p => p.Amount),
            });
    }

    private sealed class MemberProjection
    {
        public int MemberId { get; init; }
        public string LastName { get; init; } = "";
        public string FirstName { get; init; } = "";
        public string? MiddleName { get; init; }
        public DateOnly BirthDate { get; init; }
        public Gender Gender { get; init; }
        public string Phone { get; init; } = "";
        public string? Email { get; init; }
        public DateOnly RegistrationDate { get; init; }
        public string? Active { get; init; }
        public decimal Price { get; init; }
        public decimal Paid { get; init; }
    }

    public Member? Get(int id)
    {
        using var ctx = Db.Create();
        return ctx.Members.AsNoTracking().FirstOrDefault(m => m.MemberId == id);
    }

    public List<LookupItem> Lookup()
    {
        using var ctx = Db.Create();
        return ctx.Members.AsNoTracking().OrderBy(m => m.LastName).ThenBy(m => m.FirstName)
            .Select(m => new { m.MemberId, m.LastName, m.FirstName, m.Phone }).ToList()
            .Select(m => new LookupItem(m.MemberId, $"{m.LastName} {m.FirstName} ({m.Phone})")).ToList();
    }

    public int Create(Member m)
    {
        Normalize(m);
        if (m.RegistrationDate == default) m.RegistrationDate = Clock.Today;
        using var ctx = Db.Create();
        Validate(ctx, m);
        m.MemberId = 0;
        ctx.Members.Add(m);
        Save(ctx);
        return m.MemberId;
    }

    public void Update(Member m)
    {
        Normalize(m);
        using var ctx = Db.Create();
        var e = ctx.Members.Find(m.MemberId) ?? throw new BusinessRuleException("Клієнта не знайдено.");
        Validate(ctx, m);
        ctx.Entry(e).CurrentValues.SetValues(m);
        Save(ctx);
    }

    public void Delete(int id) => DeleteById<Member>(id, ctx =>
    {
        var m = ctx.Members.Where(x => x.MemberId == id)
            .Select(x => new { x.LastName, x.FirstName, Ms = x.Memberships.Count, Bk = x.Bookings.Count }).First();
        return $"Неможливо видалити клієнта «{m.LastName} {m.FirstName}»: у нього {m.Ms} абонемент(ів) і {m.Bk} запис(ів) на заняття. " +
               "Видалення заборонене, щоб зберегти історію оплат і відвідувань.";
    });

    private static void Normalize(Member m)
    {
        m.LastName = Text(m.LastName); m.FirstName = Text(m.FirstName); m.MiddleName = Rules.Clean(m.MiddleName);
        m.Phone = Rules.NormalizePhone(m.Phone); m.Email = Rules.Clean(m.Email)?.ToLowerInvariant();
    }

    private void Validate(SportClubContext ctx, Member m)
    {
        var today = Clock.Today;
        var c = new Check()
            .Name(nameof(m.LastName), m.LastName, "Прізвище")
            .Name(nameof(m.FirstName), m.FirstName, "Ім'я")
            .Name(nameof(m.MiddleName), m.MiddleName, "По батькові", required: false)
            .Phone(nameof(m.Phone), m.Phone)
            .Email(nameof(m.Email), m.Email)
            .That(Enum.IsDefined(m.Gender), nameof(m.Gender), "Оберіть стать.")
            .That(m.RegistrationDate <= today, nameof(m.RegistrationDate), "Дата реєстрації не може бути в майбутньому.");
        if (m.BirthDate > today) c.Add(nameof(m.BirthDate), "Дата народження не може бути в майбутньому.");
        else if (m.BirthDate < new DateOnly(1920, 1, 1) || Rules.Age(m.BirthDate, today) > 100) c.Add(nameof(m.BirthDate), "Перевірте дату народження: вік понад 100 років.");
        else if (Rules.Age(m.BirthDate, m.RegistrationDate) < 14) c.Add(nameof(m.BirthDate), "Клієнт має бути не молодшим за 14 років на дату реєстрації.");
        if (!c.HasErrors)
        {
            if (ctx.Members.Any(x => x.Phone == m.Phone && x.MemberId != m.MemberId))
                c.Add(nameof(m.Phone), "Клієнт з таким номером телефону вже зареєстрований.");
            if (m.Email is not null && ctx.Members.Any(x => x.Email == m.Email && x.MemberId != m.MemberId))
                c.Add(nameof(m.Email), "Клієнт з такою електронною поштою вже зареєстрований.");
        }
        c.ThrowIfAny();
    }
}

/// <summary>Тренери.</summary>
public sealed class TrainerService(SportClubDb db, IClock clock) : ServiceBase(db, clock)
{
    public List<TrainerRow> Search(TrainerFilter f)
    {
        using var ctx = Db.Create();
        var now = Clock.Now;
        var q = ctx.Trainers.AsNoTracking();
        foreach (var w in Words(f.Name))
            q = q.Where(t => t.LastName.Contains(w) || t.FirstName.Contains(w) || (t.MiddleName != null && t.MiddleName.Contains(w)));
        if (!string.IsNullOrWhiteSpace(f.Specialization)) q = q.Where(t => t.Specialization.Contains(f.Specialization.Trim()));
        if (f.OnlyActive) q = q.Where(t => t.IsActive);
        var rows = (from t in q
                    join st in ctx.TrainerStats on t.TrainerId equals st.TrainerId into sts
                    from st in sts.DefaultIfEmpty()
                    orderby t.LastName, t.FirstName
                    select new
                    {
                        t.TrainerId, t.LastName, t.FirstName, t.MiddleName, t.Specialization, t.Phone, t.Email, t.HireDate, t.Salary, t.IsActive,
                        Classes = t.Classes.Count, Future = t.Classes.Count(c => c.StartTime >= now),
                        Fill = (decimal?)st.AvgFillPct ?? 0m,
                    }).ToList();
        return rows.Select(t => new TrainerRow(t.TrainerId, $"{t.LastName} {t.FirstName} {t.MiddleName}".TrimEnd(), t.Specialization,
            t.Phone, t.Email, t.HireDate, t.Salary, t.IsActive ? "так" : "ні", t.Classes, t.Future, t.Fill)).ToList();
    }

    public Trainer? Get(int id)
    {
        using var ctx = Db.Create();
        return ctx.Trainers.AsNoTracking().FirstOrDefault(t => t.TrainerId == id);
    }

    public List<LookupItem> Lookup(bool onlyActive = false)
    {
        using var ctx = Db.Create();
        return ctx.Trainers.AsNoTracking().Where(t => !onlyActive || t.IsActive).OrderBy(t => t.LastName)
            .Select(t => new { t.TrainerId, t.LastName, t.FirstName, t.MiddleName }).ToList()
            .Select(t => new LookupItem(t.TrainerId, Q.Initials(t.LastName, t.FirstName, t.MiddleName))).ToList();
    }

    public int Create(Trainer t)
    {
        Normalize(t);
        using var ctx = Db.Create();
        Validate(ctx, t);
        t.TrainerId = 0;
        ctx.Trainers.Add(t);
        Save(ctx);
        return t.TrainerId;
    }

    public void Update(Trainer t)
    {
        Normalize(t);
        using var ctx = Db.Create();
        var e = ctx.Trainers.Find(t.TrainerId) ?? throw new BusinessRuleException("Тренера не знайдено.");
        Validate(ctx, t);
        if (e.IsActive && !t.IsActive)
        {
            var now = Clock.Now;
            var future = ctx.Schedule.Count(s => s.TrainerId == t.TrainerId && s.StartTime >= now);
            if (future > 0)
                throw new ValidationException(nameof(t.IsActive),
                    $"У тренера {future} запланованих занять. Перш ніж позначити його неактивним, передайте ці заняття іншому тренерові.");
        }
        ctx.Entry(e).CurrentValues.SetValues(t);
        Save(ctx);
    }

    public void Delete(int id) => DeleteById<Trainer>(id, ctx =>
    {
        var t = ctx.Trainers.Where(x => x.TrainerId == id).Select(x => new { x.LastName, x.FirstName, N = x.Classes.Count }).First();
        return $"Неможливо видалити тренера «{t.LastName} {t.FirstName}»: за ним у розкладі {t.N} занять. " +
               "Якщо тренер звільнився, зніміть позначку «Працює».";
    });

    private static void Normalize(Trainer t)
    {
        t.LastName = Text(t.LastName); t.FirstName = Text(t.FirstName); t.MiddleName = Rules.Clean(t.MiddleName);
        t.Phone = Rules.NormalizePhone(t.Phone); t.Email = Rules.Clean(t.Email)?.ToLowerInvariant();
        t.Specialization = Text(t.Specialization);
    }

    private void Validate(SportClubContext ctx, Trainer t)
    {
        var c = new Check()
            .Name(nameof(t.LastName), t.LastName, "Прізвище")
            .Name(nameof(t.FirstName), t.FirstName, "Ім'я")
            .Name(nameof(t.MiddleName), t.MiddleName, "По батькові", required: false)
            .Phone(nameof(t.Phone), t.Phone)
            .Email(nameof(t.Email), t.Email)
            .Required(nameof(t.Specialization), t.Specialization, "Спеціалізація")
            .MaxLength(nameof(t.Specialization), t.Specialization, 60, "Спеціалізація")
            .Range(nameof(t.Salary), t.Salary, 8000, 200000, "Зарплата")
            .That(t.HireDate >= new DateOnly(1990, 1, 1) && t.HireDate <= Clock.Today, nameof(t.HireDate),
                  "Дата прийому — не раніше 01.01.1990 і не пізніше сьогоднішньої.");
        if (!c.HasErrors)
        {
            if (ctx.Trainers.Any(x => x.Phone == t.Phone && x.TrainerId != t.TrainerId))
                c.Add(nameof(t.Phone), "Тренер з таким номером телефону вже є в базі.");
            if (t.Email is not null && ctx.Trainers.Any(x => x.Email == t.Email && x.TrainerId != t.TrainerId))
                c.Add(nameof(t.Email), "Тренер з такою електронною поштою вже є в базі.");
        }
        c.ThrowIfAny();
    }
}

/// <summary>Зали.</summary>
public sealed class HallService(SportClubDb db, IClock clock) : ServiceBase(db, clock)
{
    public List<HallRow> Search(HallFilter f)
    {
        using var ctx = Db.Create();
        var now = Clock.Now;
        var q = ctx.Halls.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(f.Name)) q = q.Where(h => h.Name.Contains(f.Name.Trim()));
        if (f.MinCapacity is { } mc) q = q.Where(h => h.Capacity >= mc);
        return q.OrderBy(h => h.Name)
            .Select(h => new HallRow(h.HallId, h.Name, h.Capacity, h.AreaSqM, h.Classes.Count, h.Classes.Count(c => c.StartTime >= now)))
            .ToList();
    }

    public Hall? Get(int id)
    {
        using var ctx = Db.Create();
        return ctx.Halls.AsNoTracking().FirstOrDefault(h => h.HallId == id);
    }

    public List<LookupItem> Lookup()
    {
        using var ctx = Db.Create();
        return ctx.Halls.AsNoTracking().OrderBy(h => h.Name)
            .Select(h => new { h.HallId, h.Name, h.Capacity }).ToList()
            .Select(h => new LookupItem(h.HallId, $"{h.Name} (до {h.Capacity} осіб)")).ToList();
    }

    public int Create(Hall h)
    {
        h.Name = Text(h.Name);
        using var ctx = Db.Create();
        Validate(ctx, h);
        h.HallId = 0;
        ctx.Halls.Add(h);
        Save(ctx);
        return h.HallId;
    }

    public void Update(Hall h)
    {
        h.Name = Text(h.Name);
        using var ctx = Db.Create();
        var e = ctx.Halls.Find(h.HallId) ?? throw new BusinessRuleException("Зал не знайдено.");
        Validate(ctx, h);
        var now = Clock.Now;
        var maxPlanned = ctx.Schedule.Where(s => s.HallId == h.HallId && s.StartTime >= now).Max(s => (int?)s.MaxParticipants) ?? 0;
        if (h.Capacity < maxPlanned)
            throw new ValidationException(nameof(h.Capacity),
                $"У залі заплановано заняття з лімітом {maxPlanned} учасників — місткість не може бути меншою.");
        ctx.Entry(e).CurrentValues.SetValues(h);
        Save(ctx);
    }

    public void Delete(int id) => DeleteById<Hall>(id, ctx =>
    {
        var h = ctx.Halls.Where(x => x.HallId == id).Select(x => new { x.Name, N = x.Classes.Count }).First();
        return $"Неможливо видалити зал «{h.Name}»: у ньому заплановано {h.N} занять. Спершу перенесіть або видаліть ці заняття.";
    });

    private static void Validate(SportClubContext ctx, Hall h)
    {
        var c = new Check()
            .Required(nameof(h.Name), h.Name, "Назва")
            .MaxLength(nameof(h.Name), h.Name, 60, "Назва")
            .Range(nameof(h.Capacity), h.Capacity, 1, 200, "Місткість")
            .That(h.AreaSqM > 0 && h.AreaSqM <= 5000, nameof(h.AreaSqM), "Площа має бути більшою за 0 і не більшою за 5000 м².");
        if (!c.HasErrors && ctx.Halls.Any(x => x.Name == h.Name && x.HallId != h.HallId))
            c.Add(nameof(h.Name), "Зал з такою назвою вже існує.");
        c.ThrowIfAny();
    }
}

/// <summary>Види занять.</summary>
public sealed class ActivityService(SportClubDb db, IClock clock) : ServiceBase(db, clock)
{
    public List<ActivityRow> Search(ActivityFilter f)
    {
        using var ctx = Db.Create();
        var now = Clock.Now;
        var q = ctx.Activities.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(f.Name)) q = q.Where(a => a.Name.Contains(f.Name.Trim()) || (a.Description != null && a.Description.Contains(f.Name.Trim())));
        if (f.Level is { } l) q = q.Where(a => a.Level == l);
        return q.OrderBy(a => a.Name)
            .Select(a => new { a.ActivityId, a.Name, a.Level, a.Description, N = a.Classes.Count, F = a.Classes.Count(c => c.StartTime >= now) })
            .ToList()
            .Select(a => new ActivityRow(a.ActivityId, a.Name, a.Level.Ua(), a.Description, a.N, a.F)).ToList();
    }

    public Activity? Get(int id)
    {
        using var ctx = Db.Create();
        return ctx.Activities.AsNoTracking().FirstOrDefault(a => a.ActivityId == id);
    }

    public List<LookupItem> Lookup()
    {
        using var ctx = Db.Create();
        return ctx.Activities.AsNoTracking().OrderBy(a => a.Name).Select(a => new LookupItem(a.ActivityId, a.Name)).ToList();
    }

    public int Create(Activity a)
    {
        Normalize(a);
        using var ctx = Db.Create();
        Validate(ctx, a);
        a.ActivityId = 0;
        ctx.Activities.Add(a);
        Save(ctx);
        return a.ActivityId;
    }

    public void Update(Activity a)
    {
        Normalize(a);
        using var ctx = Db.Create();
        var e = ctx.Activities.Find(a.ActivityId) ?? throw new BusinessRuleException("Вид заняття не знайдено.");
        Validate(ctx, a);
        ctx.Entry(e).CurrentValues.SetValues(a);
        Save(ctx);
    }

    public void Delete(int id) => DeleteById<Activity>(id, ctx =>
    {
        var a = ctx.Activities.Where(x => x.ActivityId == id).Select(x => new { x.Name, N = x.Classes.Count }).First();
        return $"Неможливо видалити вид заняття «{a.Name}»: він використовується в розкладі ({a.N} занять).";
    });

    private static void Normalize(Activity a)
    {
        a.Name = Text(a.Name);
        a.Description = Rules.Clean(a.Description);
    }

    private static void Validate(SportClubContext ctx, Activity a)
    {
        var c = new Check()
            .Required(nameof(a.Name), a.Name, "Назва")
            .MaxLength(nameof(a.Name), a.Name, 60, "Назва")
            .MaxLength(nameof(a.Description), a.Description, 300, "Опис")
            .That(Enum.IsDefined(a.Level), nameof(a.Level), "Оберіть рівень складності.");
        if (!c.HasErrors && ctx.Activities.Any(x => x.Name == a.Name && x.ActivityId != a.ActivityId))
            c.Add(nameof(a.Name), "Вид заняття з такою назвою вже існує.");
        c.ThrowIfAny();
    }
}

/// <summary>Типи абонементів (тарифи).</summary>
public sealed class MembershipTypeService(SportClubDb db, IClock clock) : ServiceBase(db, clock)
{
    public List<MembershipTypeRow> Search(MembershipTypeFilter f)
    {
        using var ctx = Db.Create();
        var q = ctx.MembershipTypes.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(f.Name)) q = q.Where(t => t.Name.Contains(f.Name.Trim()));
        if (f.OnlyActive) q = q.Where(t => t.IsActive);
        return q.OrderBy(t => t.Price)
            .Select(t => new { t.TypeId, t.Name, t.DurationDays, t.VisitsLimit, t.Price, t.IsActive, Sold = t.Memberships.Count })
            .ToList()
            .Select(t => new MembershipTypeRow(t.TypeId, t.Name, t.DurationDays, t.VisitsLimit?.ToString() ?? "без обмежень",
                t.Price, Math.Round(t.Price / t.DurationDays, 2), t.IsActive ? "так" : "ні", t.Sold)).ToList();
    }

    public MembershipType? Get(int id)
    {
        using var ctx = Db.Create();
        return ctx.MembershipTypes.AsNoTracking().FirstOrDefault(t => t.TypeId == id);
    }

    public List<MembershipType> All(bool onlyActive)
    {
        using var ctx = Db.Create();
        return ctx.MembershipTypes.AsNoTracking().Where(t => !onlyActive || t.IsActive).OrderBy(t => t.Price).ToList();
    }

    public List<LookupItem> Lookup()
    {
        using var ctx = Db.Create();
        return ctx.MembershipTypes.AsNoTracking().OrderBy(t => t.Price).Select(t => new LookupItem(t.TypeId, t.Name)).ToList();
    }

    public int Create(MembershipType t)
    {
        t.Name = Text(t.Name);
        using var ctx = Db.Create();
        Validate(ctx, t);
        t.TypeId = 0;
        ctx.MembershipTypes.Add(t);
        Save(ctx);
        return t.TypeId;
    }

    public void Update(MembershipType t)
    {
        t.Name = Text(t.Name);
        using var ctx = Db.Create();
        var e = ctx.MembershipTypes.Find(t.TypeId) ?? throw new BusinessRuleException("Тип абонемента не знайдено.");
        Validate(ctx, t);
        ctx.Entry(e).CurrentValues.SetValues(t);
        Save(ctx);
    }

    public void Delete(int id) => DeleteById<MembershipType>(id, ctx =>
    {
        var t = ctx.MembershipTypes.Where(x => x.TypeId == id).Select(x => new { x.Name, N = x.Memberships.Count }).First();
        return $"Неможливо видалити тип «{t.Name}»: за ним продано {t.N} абонементів. Щоб припинити продаж, зніміть позначку «У продажу».";
    });

    private static void Validate(SportClubContext ctx, MembershipType t)
    {
        var c = new Check()
            .Required(nameof(t.Name), t.Name, "Назва")
            .MaxLength(nameof(t.Name), t.Name, 60, "Назва")
            .Range(nameof(t.DurationDays), t.DurationDays, 1, 730, "Тривалість, днів")
            .Range(nameof(t.Price), t.Price, 0, 100000, "Ціна")
            .That(t.VisitsLimit is null or (>= 1 and <= 500), nameof(t.VisitsLimit), "Ліміт відвідувань — від 1 до 500 або «без обмежень».");
        if (!c.HasErrors && ctx.MembershipTypes.Any(x => x.Name == t.Name && x.TypeId != t.TypeId))
            c.Add(nameof(t.Name), "Тип абонемента з такою назвою вже існує.");
        c.ThrowIfAny();
    }
}
