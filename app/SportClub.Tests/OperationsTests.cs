using Microsoft.EntityFrameworkCore;
using SportClub.Core;
using SportClub.Data.Entities;

namespace SportClub.Tests;

/// <summary>Абонементи, заморожування, оплати, розклад, бронювання — CRUD і бізнес-правила.</summary>
[Collection("db")]
public sealed class OperationsTests(DbFixture f)
{
    private SportClubServices S => f.S;
    private static readonly DateOnly Today = DateOnly.FromDateTime(DbFixture.Now);

    private int NewMember()
    {
        return S.Members.Create(new Member
        {
            LastName = "Операційний", FirstName = "Клієнт", BirthDate = new DateOnly(1990, 5, 5), Gender = Gender.M,
            Phone = DbFixture.NewPhone(), RegistrationDate = Today,
        });
    }

    private int NewMembership(int memberId, int typeId = 3, DateOnly? start = null)
    {
        var type = S.Types.Get(typeId)!;
        var s = start ?? Today;
        return S.Memberships.Create(new Membership
        {
            MemberId = memberId, TypeId = typeId, StartDate = s, EndDate = Core.Services.MembershipService.DefaultEnd(type, s), Price = type.Price,
        });
    }

    /// <summary>Майбутнє заняття з вільними місцями у вказаний день.</summary>
    private int FreeClass(DateOnly day, int exceptMember = 0) => f.Scalar<int>($"""
        SELECT TOP 1 ScheduleId FROM vw_ScheduleDetails d
        WHERE CAST(StartTime AS DATE) = '{day:yyyy-MM-dd}' AND FreePlaces > 1
          AND NOT EXISTS (SELECT 1 FROM Bookings b WHERE b.ScheduleId = d.ScheduleId AND b.MemberId = {exceptMember})
        ORDER BY StartTime
        """);

    // ------------------------------------------------------------ Абонементи
    [Fact]
    public void Membership_Crud_And_Overlap()
    {
        var m = NewMember();
        var id = NewMembership(m);
        var ms = S.Memberships.Get(id)!;
        Assert.Equal(Today.AddDays(29), ms.EndDate);
        Assert.Contains(S.Memberships.Search(new MembershipFilter { Member = "Операційний", State = MembershipState.Active }), r => r.Id == id && r.Debt == 1400);

        var overlap = Assert.Throws<ValidationException>(() => NewMembership(m, 2, Today.AddDays(10)));
        Assert.Contains("перетинається", overlap.Errors[nameof(Membership.StartDate)]);

        ms.Status = MembershipStatus.Cancelled;
        S.Memberships.Update(ms);
        Assert.Contains(S.Memberships.Search(new MembershipFilter { Member = "Операційний", State = MembershipState.Cancelled }), r => r.Id == id && r.Debt == 0);
        S.Memberships.Delete(id);
        Assert.Null(S.Memberships.Get(id));
    }

    [Fact]
    public void Membership_Edit_KeepsLinkedDataConsistent()
    {
        var m = NewMember();
        var id = NewMembership(m);   // місячний, 1400 грн
        S.Payments.Create(new Payment { MembershipId = id, Amount = 1000, PaymentDate = DbFixture.Now, Method = PaymentMethod.Cash });
        S.Bookings.Create(new Booking { MemberId = m, ScheduleId = FreeClass(Today.AddDays(6), m) });

        var ms = S.Memberships.Get(id)!;
        ms.MemberId = NewMember();
        Assert.True(Assert.Throws<ValidationException>(() => S.Memberships.Update(ms)).Errors.ContainsKey(nameof(Membership.MemberId)));

        ms = S.Memberships.Get(id)!;
        ms.Price = 900;   // менше, ніж уже сплачено
        Assert.Contains("сплачену суму", Assert.Throws<ValidationException>(() => S.Memberships.Update(ms)).Errors[nameof(Membership.Price)]);

        ms = S.Memberships.Get(id)!;
        ms.EndDate = Today.AddDays(3);   // запис на заняття через 6 днів залишився б без абонемента
        Assert.Contains("скасуйте", Assert.Throws<ValidationException>(() => S.Memberships.Update(ms)).Errors[nameof(Membership.EndDate)]);

        ms = S.Memberships.Get(id)!;
        ms.Status = MembershipStatus.Cancelled;
        Assert.True(Assert.Throws<ValidationException>(() => S.Memberships.Update(ms)).Errors.ContainsKey(nameof(Membership.Status)));
    }

    [Fact]
    public void Membership_UsedVisits_CountActiveBookings()
    {
        var m = NewMember();
        var id = NewMembership(m, 1);   // пробний тиждень: 3 відвідування
        S.Bookings.Create(new Booking { MemberId = m, ScheduleId = FreeClass(Today.AddDays(2), m) });
        S.Bookings.Create(new Booking { MemberId = m, ScheduleId = FreeClass(Today.AddDays(3), m) });
        var row = S.Memberships.Search(new MembershipFilter { Member = "Операційний" }).Single(r => r.Id == id);
        Assert.Equal("2 / 3", row.Visits);   // так само рахує ліміт у тригері 50013
    }

    [Fact]
    public void Membership_InvalidInput()
    {
        var m = NewMember();
        var ex = Assert.Throws<ValidationException>(() => S.Memberships.Create(new Membership
        { MemberId = m, TypeId = 8, StartDate = Today, EndDate = Today.AddDays(-1), Price = -1 }));
        Assert.True(ex.Errors.Keys.ToHashSet().IsSupersetOf(["TypeId", "EndDate", "Price"]));   // тип 8 знято з продажу
    }

    [Fact]
    public void Membership_DeleteWithPayments_IsRejected()
    {
        var id = f.Scalar<int>("SELECT TOP 1 MembershipId FROM Payments ORDER BY PaymentId");
        var ex = Assert.Throws<BusinessRuleException>(() => S.Memberships.Delete(id));
        Assert.Contains("оплат", ex.Message);
        Assert.Contains("Скасований", ex.Message);
    }

    // ------------------------------------------------------------ Оплати
    [Fact]
    public void Payment_Crud_And_Overpayment()
    {
        var ms = NewMembership(NewMember());
        var id = S.Payments.Create(new Payment { MembershipId = ms, Amount = 1000, PaymentDate = DbFixture.Now, Method = PaymentMethod.Cash });
        Assert.Equal(400, S.Payments.Remaining(ms));
        var over = Assert.Throws<ValidationException>(() =>
            S.Payments.Create(new Payment { MembershipId = ms, Amount = 500, PaymentDate = DbFixture.Now, Method = PaymentMethod.Card }));
        Assert.Contains("400", over.Errors[nameof(Payment.Amount)]);
        var p = S.Payments.Get(id)!;
        p.Amount = 1400; p.Method = PaymentMethod.Online;
        S.Payments.Update(p);
        Assert.Equal(0, S.Payments.Remaining(ms));
        Assert.Contains(S.Payments.Search(new PaymentFilter { Member = "Операційний", Method = PaymentMethod.Online, From = Today, To = Today }), r => r.Id == id);
        S.Payments.Delete(id);
        Assert.Equal(1400, S.Payments.Remaining(ms));
    }

    [Fact]
    public void Payment_ZeroAndFutureDate_AreRejected()
    {
        var ms = NewMembership(NewMember());
        var ex = Assert.Throws<ValidationException>(() =>
            S.Payments.Create(new Payment { MembershipId = ms, Amount = 0, PaymentDate = DbFixture.Now.AddDays(3), Method = PaymentMethod.Cash }));
        Assert.True(ex.Errors.ContainsKey(nameof(Payment.Amount)) && ex.Errors.ContainsKey(nameof(Payment.PaymentDate)));
    }

    // ------------------------------------------------------------ Заморожування (процедура usp_FreezeMembership)
    [Fact]
    public void Freeze_ExtendsMembership_AndDeleteRestores()
    {
        var ms = NewMembership(NewMember(), 5);   // квартальний
        var end = S.Memberships.Get(ms)!.EndDate;
        var id = S.Freezes.Create(new MembershipFreeze { MembershipId = ms, StartDate = Today.AddDays(10), EndDate = Today.AddDays(19), Reason = "Відпустка" });
        Assert.Equal(end.AddDays(10), S.Memberships.Get(ms)!.EndDate);

        var fr = S.Freezes.Get(id)!;
        fr.EndDate = Today.AddDays(14);   // скоротили до 5 днів
        S.Freezes.Update(fr);
        Assert.Equal(end.AddDays(5), S.Memberships.Get(ms)!.EndDate);

        S.Freezes.Delete(id);
        Assert.Equal(end, S.Memberships.Get(ms)!.EndDate);
    }

    [Fact]
    public void Freeze_InProgress_IsShortenedNotDeleted()
    {
        var ms = NewMembership(NewMember(), 5);
        var end = S.Memberships.Get(ms)!.EndDate;
        var id = S.Freezes.Create(new MembershipFreeze { MembershipId = ms, StartDate = Today, EndDate = Today.AddDays(9) });   // уже триває
        var ex = Assert.Throws<BusinessRuleException>(() => S.Freezes.Delete(id));
        Assert.Contains("змініть дату закінчення", ex.Message);

        var fr = S.Freezes.Get(id)!;
        fr.EndDate = Today;   // клієнт повертається завтра
        S.Freezes.Update(fr);
        Assert.Equal(end.AddDays(1), S.Memberships.Get(ms)!.EndDate);   // зараховано лише використаний 1 день
    }

    [Fact]
    public void Freeze_Rules()
    {
        var ms = NewMembership(NewMember(), 5);
        var tooLong = Assert.Throws<ValidationException>(() => S.Freezes.Create(new MembershipFreeze { MembershipId = ms, StartDate = Today.AddDays(1), EndDate = Today.AddDays(40) }));
        Assert.True(tooLong.Errors.ContainsKey(nameof(MembershipFreeze.EndDate)));
        var past = Assert.Throws<ValidationException>(() => S.Freezes.Create(new MembershipFreeze { MembershipId = ms, StartDate = Today.AddDays(-3), EndDate = Today.AddDays(2) }));
        Assert.True(past.Errors.ContainsKey(nameof(MembershipFreeze.StartDate)));
        S.Freezes.Create(new MembershipFreeze { MembershipId = ms, StartDate = Today.AddDays(5), EndDate = Today.AddDays(24) });
        var total = Assert.Throws<ValidationException>(() => S.Freezes.Create(new MembershipFreeze { MembershipId = ms, StartDate = Today.AddDays(40), EndDate = Today.AddDays(54) }));
        Assert.Contains("Сумарно", total.Errors[nameof(MembershipFreeze.EndDate)]);
    }

    [Fact]
    public void Freeze_WithBookingsInPeriod_IsRejected()
    {
        var m = NewMember();
        var ms = NewMembership(m, 5);
        var day = Today.AddDays(3);
        S.Bookings.Create(new Booking { MemberId = m, ScheduleId = FreeClass(day, m) });
        var ex = Assert.Throws<ValidationException>(() => S.Freezes.Create(new MembershipFreeze { MembershipId = ms, StartDate = day, EndDate = day.AddDays(3) }));
        Assert.Contains("скасуйте", ex.Errors[nameof(MembershipFreeze.StartDate)]);
    }

    // ------------------------------------------------------------ Розклад
    private ScheduleEntry NewClass(DateTime start, int hall = 7, int trainer = 9, int max = 10) => new()
    { ActivityId = 15, TrainerId = trainer, HallId = hall, StartTime = start, DurationMin = 60, MaxParticipants = max };

    [Fact]
    public void Schedule_Crud()
    {
        var start = new DateTime(2026, 12, 9, 14, 0, 0);
        var id = S.Schedule.Create(NewClass(start));
        var s = S.Schedule.Get(id)!;
        s.MaxParticipants = 20; s.DurationMin = 90;
        S.Schedule.Update(s);
        Assert.Contains(S.Schedule.Search(new ScheduleFilter { From = new DateOnly(2026, 12, 9), To = new DateOnly(2026, 12, 9), HallId = 7, OnlyWithFreePlaces = true }),
            r => r.Id == id && r.MaxParticipants == 20 && r.Time == "14:00–15:30");
        S.Schedule.Delete(id);
        Assert.Null(S.Schedule.Get(id));
    }

    [Fact]
    public void Schedule_Conflicts_AreDetected()
    {
        var existing = f.Scalar<DateTime>("SELECT TOP 1 StartTime FROM Schedule WHERE HallId = 2 AND StartTime > '2026-12-08' ORDER BY StartTime");
        var trainerOfExisting = f.Scalar<int>($"SELECT TrainerId FROM Schedule WHERE HallId = 2 AND StartTime = '{existing:yyyy-MM-dd HH:mm:ss}'");
        var hallClash = Assert.Throws<ValidationException>(() => S.Schedule.Create(NewClass(existing.AddMinutes(30), hall: 2, trainer: 9)));
        Assert.Contains("Зал зайнятий", hallClash.Errors[nameof(ScheduleEntry.HallId)]);
        var trainerClash = Assert.Throws<ValidationException>(() => S.Schedule.Create(NewClass(existing.AddMinutes(15), hall: 7, trainer: trainerOfExisting)));
        Assert.Contains("Тренер у цей час", trainerClash.Errors[nameof(ScheduleEntry.TrainerId)]);
    }

    [Fact]
    public void Schedule_InvalidInput()
    {
        var ex = Assert.Throws<ValidationException>(() => S.Schedule.Create(NewClass(new DateTime(2026, 12, 1, 12, 0, 0), hall: 5, max: 50)));
        Assert.True(ex.Errors.ContainsKey(nameof(ScheduleEntry.StartTime)));          // у минулому
        Assert.True(ex.Errors.ContainsKey(nameof(ScheduleEntry.MaxParticipants)));    // більше за місткість (16)
        var night = Assert.Throws<ValidationException>(() => S.Schedule.Create(NewClass(new DateTime(2026, 12, 10, 22, 30, 0))));
        Assert.True(night.Errors.ContainsKey(nameof(ScheduleEntry.StartTime)));
        var inactive = Assert.Throws<ValidationException>(() => S.Schedule.Create(NewClass(new DateTime(2026, 12, 10, 15, 0, 0), trainer: 10)));
        Assert.Contains("не працює", inactive.Errors[nameof(ScheduleEntry.TrainerId)]);
    }

    [Fact]
    public void Schedule_ReduceBelowBooked_And_DeletePast()
    {
        var busy = f.Scalar<int>("SELECT TOP 1 ScheduleId FROM vw_ScheduleDetails WHERE StartTime > '2026-12-06' AND Booked >= 3 ORDER BY StartTime");
        var s = S.Schedule.Get(busy)!;
        s.MaxParticipants = 1;
        var ex = Assert.Throws<ValidationException>(() => S.Schedule.Update(s));
        Assert.Contains("вже записано", ex.Errors[nameof(ScheduleEntry.MaxParticipants)]);
        var past = f.Scalar<int>("SELECT TOP 1 ScheduleId FROM vw_ScheduleDetails WHERE StartTime < '2026-12-01' AND Attended > 0");
        Assert.Throws<BusinessRuleException>(() => S.Schedule.Delete(past));
    }

    // ------------------------------------------------------------ Бронювання
    [Fact]
    public void Booking_Crud_And_Status()
    {
        var m = NewMember(); NewMembership(m);
        var cls = FreeClass(Today.AddDays(4), m);
        var id = S.Bookings.Create(new Booking { MemberId = m, ScheduleId = cls });
        Assert.Equal(BookingStatus.Booked, S.Bookings.Get(id)!.Status);
        var early = Assert.Throws<ValidationException>(() => S.Bookings.SetStatus(id, BookingStatus.Attended));
        Assert.Contains("після початку", early.Errors[nameof(Booking.Status)]);
        S.Bookings.SetStatus(id, BookingStatus.Cancelled);
        S.Bookings.SetStatus(id, BookingStatus.Booked);
        Assert.Contains(S.Bookings.Search(new BookingFilter { Member = "Операційний", Status = BookingStatus.Booked }), r => r.Id == id);
        var dup = Assert.Throws<ValidationException>(() => S.Bookings.Create(new Booking { MemberId = m, ScheduleId = cls }));
        Assert.Contains("записаний на це заняття", dup.Errors[nameof(Booking.MemberId)]);
        S.Bookings.Delete(id);
        Assert.Null(S.Bookings.Get(id));
    }

    [Fact]
    public void Booking_WithoutMembership_IsRejected()
    {
        var m = NewMember();
        var ex = Assert.Throws<ValidationException>(() => S.Bookings.Create(new Booking { MemberId = m, ScheduleId = FreeClass(Today.AddDays(5)) }));
        Assert.Contains("чинного абонемента", ex.Errors[nameof(Booking.MemberId)]);
    }

    [Fact]
    public void Booking_FullClass_IsRejected()
    {
        var full = f.Scalar<int>("SELECT TOP 1 ScheduleId FROM vw_ScheduleDetails WHERE StartTime > '2026-12-06' AND FreePlaces = 0 ORDER BY StartTime");
        var m = NewMember(); NewMembership(m);
        var ex = Assert.Throws<ValidationException>(() => S.Bookings.Create(new Booking { MemberId = m, ScheduleId = full }));
        Assert.Contains("немає вільних місць", ex.Errors[nameof(Booking.ScheduleId)]);
    }

    [Fact]
    public void Booking_VisitsLimit_IsEnforced()
    {
        var m = NewMember();
        NewMembership(m, 1);   // пробний тиждень: 3 відвідування
        for (var i = 1; i <= 3; i++) S.Bookings.Create(new Booking { MemberId = m, ScheduleId = FreeClass(Today.AddDays(i), m) });
        var ex = Assert.Throws<ValidationException>(() => S.Bookings.Create(new Booking { MemberId = m, ScheduleId = FreeClass(Today.AddDays(5), m) }));
        Assert.Contains("ліміт відвідувань", ex.Errors[nameof(Booking.MemberId)]);
    }

    [Fact]
    public void Booking_CancelAfterStart_IsRejected()
    {
        var past = f.Scalar<int>("SELECT TOP 1 BookingId FROM Bookings b JOIN Schedule s ON s.ScheduleId = b.ScheduleId WHERE s.StartTime < '2026-12-01' AND b.Status = 'Attended'");
        var ex = Assert.Throws<ValidationException>(() => S.Bookings.SetStatus(past, BookingStatus.Cancelled));
        Assert.Contains("Не прийшов", ex.Errors[nameof(Booking.Status)]);
        S.Bookings.SetStatus(past, BookingStatus.NoShow);   // виправлення відмітки дозволене
        S.Bookings.SetStatus(past, BookingStatus.Attended);
    }

    [Fact]
    public void Booking_PastClass_CannotBeDeleted()
    {
        var past = f.Scalar<int>("SELECT TOP 1 BookingId FROM Bookings b JOIN Schedule s ON s.ScheduleId = b.ScheduleId WHERE s.StartTime < '2026-12-01'");
        var ex = Assert.Throws<BusinessRuleException>(() => S.Bookings.Delete(past));
        Assert.Contains("історії відвідувань", ex.Message);
    }

    // ------------------------------------------------------------ Третій рівень: тригери та обмеження БД
    [Fact]
    public void DbTrigger_FullClass_IsTranslated_WhenServiceIsBypassed()
    {
        var full = f.Scalar<int>("SELECT TOP 1 ScheduleId FROM vw_ScheduleDetails WHERE StartTime > '2026-12-06' AND FreePlaces = 0 ORDER BY StartTime");
        var member = f.Scalar<int>($"""
            SELECT TOP 1 m.MemberId FROM Members m WHERE NOT EXISTS (SELECT 1 FROM Bookings b WHERE b.ScheduleId = {full} AND b.MemberId = m.MemberId)
              AND EXISTS (SELECT 1 FROM dbo.fn_ActiveMembership(m.MemberId, (SELECT CAST(StartTime AS DATE) FROM Schedule WHERE ScheduleId = {full})))
            """);
        using var ctx = S.Db.Create();
        ctx.Bookings.Add(new Booking { MemberId = member, ScheduleId = full, BookedAt = DbFixture.Now });
        var ex = Assert.Throws<DbUpdateException>(() => ctx.SaveChanges());
        var translated = DbErrors.Translate(ex);
        Assert.IsType<BusinessRuleException>(translated);
        Assert.Equal("На заняття немає вільних місць.", translated.Message);
    }

    [Fact]
    public void DbCheckConstraint_IsTranslated()
    {
        using var ctx = S.Db.Create();
        ctx.Halls.Add(new Hall { Name = "Зал без перевірки", Capacity = 500, AreaSqM = 10 });
        var ex = Assert.Throws<DbUpdateException>(() => ctx.SaveChanges());
        Assert.Equal("Місткість залу має бути від 1 до 200 осіб.", DbErrors.Translate(ex).Message);
    }

    [Fact]
    public void DbUniqueIndex_IsTranslatedToField()
    {
        var email = f.Scalar<string>("SELECT TOP 1 Email FROM Members WHERE Email IS NOT NULL");
        using var ctx = S.Db.Create();
        ctx.Members.Add(new Member { LastName = "А", FirstName = "Б", BirthDate = new DateOnly(1990, 1, 1), Phone = DbFixture.NewPhone(), Email = email, RegistrationDate = Today });
        var ex = Assert.Throws<DbUpdateException>(() => ctx.SaveChanges());
        var v = Assert.IsType<ValidationException>(DbErrors.Translate(ex));
        Assert.True(v.Errors.ContainsKey("Email"));
    }
}
