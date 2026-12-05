using SportClub.Core;
using SportClub.Data.Entities;

namespace SportClub.Tests;

/// <summary>CRUD і валідація довідникових сутностей: зали, тренери, клієнти, види занять, типи абонементів.</summary>
[Collection("db")]
public sealed class DirectoryTests(DbFixture f)
{
    private SportClubServices S => f.S;

    // ------------------------------------------------------------ Зали
    [Fact]
    public void Hall_Crud()
    {
        var id = S.Halls.Create(new Hall { Name = "Тестовий зал CRUD", Capacity = 12, AreaSqM = 60 });
        Assert.True(id > 0);
        var h = S.Halls.Get(id)!;
        Assert.Equal(12, h.Capacity);
        h.Capacity = 15; h.Name = "Тестовий зал CRUD (оновлено)";
        S.Halls.Update(h);
        Assert.Contains(S.Halls.Search(new HallFilter { Name = "CRUD (оновлено)" }), r => r.Id == id && r.Capacity == 15);
        S.Halls.Delete(id);
        Assert.Null(S.Halls.Get(id));
    }

    [Fact]
    public void Hall_DuplicateName_IsFieldError()
    {
        var ex = Assert.Throws<ValidationException>(() => S.Halls.Create(new Hall { Name = "Тренажерний зал", Capacity = 10, AreaSqM = 50 }));
        Assert.True(ex.Errors.ContainsKey(nameof(Hall.Name)));
    }

    [Theory]
    [InlineData("", 10, 50, nameof(Hall.Name))]
    [InlineData("Зал X", 0, 50, nameof(Hall.Capacity))]
    [InlineData("Зал X", 201, 50, nameof(Hall.Capacity))]
    [InlineData("Зал X", 10, 0, nameof(Hall.AreaSqM))]
    public void Hall_InvalidInput(string name, int capacity, decimal area, string field)
    {
        var ex = Assert.Throws<ValidationException>(() => S.Halls.Create(new Hall { Name = name, Capacity = capacity, AreaSqM = area }));
        Assert.True(ex.Errors.ContainsKey(field));
    }

    [Fact]
    public void Hall_CapacityBelowPlannedClasses_IsRejected()
    {
        var h = S.Halls.Get(2)!;   // зал групових програм, є заняття з лімітом 25
        h.Capacity = 5;
        var ex = Assert.Throws<ValidationException>(() => S.Halls.Update(h));
        Assert.Contains("місткість не може бути меншою", ex.Errors[nameof(Hall.Capacity)]);
    }

    [Fact]
    public void Hall_DeleteWithClasses_ShowsCount()
    {
        var expected = f.Scalar<int>("SELECT COUNT(*) FROM Schedule WHERE HallId = 1");
        var ex = Assert.Throws<BusinessRuleException>(() => S.Halls.Delete(1));
        Assert.Contains($"заплановано {expected} занять", ex.Message);
    }

    // ------------------------------------------------------------ Тренери
    private static Trainer NewTrainer() => new()
    {
        LastName = "Тестенко", FirstName = "Петро", Phone = DbFixture.NewPhone(), Email = $"t{Guid.NewGuid():N}@example.com",
        Specialization = "Йога", HireDate = new DateOnly(2024, 1, 10), Salary = 20000, IsActive = true,
    };

    [Fact]
    public void Trainer_Crud()
    {
        var t = NewTrainer();
        var id = S.Trainers.Create(t);
        var saved = S.Trainers.Get(id)!;
        saved.Salary = 25000; saved.Specialization = "Пілатес";
        S.Trainers.Update(saved);
        Assert.Contains(S.Trainers.Search(new TrainerFilter { Name = "Тестенко", Specialization = "Пілатес" }), r => r.Id == id && r.Salary == 25000);
        S.Trainers.Delete(id);
        Assert.Null(S.Trainers.Get(id));
    }

    [Theory]
    [InlineData("0671234567X", null, 20000, nameof(Trainer.Phone))]
    [InlineData(null, "bad-email", 20000, nameof(Trainer.Email))]
    [InlineData(null, null, 5000, nameof(Trainer.Salary))]
    public void Trainer_InvalidInput(string? phone, string? email, int salary, string field)
    {
        var t = NewTrainer();
        if (phone is not null) t.Phone = phone;
        if (email is not null) t.Email = email;
        t.Salary = salary;
        var ex = Assert.Throws<ValidationException>(() => S.Trainers.Create(t));
        Assert.True(ex.Errors.ContainsKey(field));
    }

    [Fact]
    public void Trainer_DeactivateWithFutureClasses_IsRejected()
    {
        var t = S.Trainers.Get(1)!;
        t.IsActive = false;
        var ex = Assert.Throws<ValidationException>(() => S.Trainers.Update(t));
        Assert.Contains("запланованих занять", ex.Errors[nameof(Trainer.IsActive)]);
    }

    [Fact]
    public void Trainer_DeleteWithClasses_IsRejected()
    {
        var ex = Assert.Throws<BusinessRuleException>(() => S.Trainers.Delete(2));
        Assert.Contains("Неможливо видалити тренера", ex.Message);
    }

    // ------------------------------------------------------------ Клієнти
    private static Member NewMember() => new()
    {
        LastName = "Перевірка", FirstName = "Олеся", MiddleName = "Іванівна", BirthDate = new DateOnly(1998, 4, 12),
        Gender = Gender.F, Phone = DbFixture.NewPhone(), RegistrationDate = new DateOnly(2026, 12, 1),
    };

    [Fact]
    public void Member_Crud_And_PhoneNormalization()
    {
        var m = NewMember();
        m.Phone = "099 555-12-34";
        var id = S.Members.Create(m);
        var saved = S.Members.Get(id)!;
        Assert.Equal("+380995551234", saved.Phone);
        saved.Email = "OLESIA.TEST@Example.com";
        S.Members.Update(saved);
        Assert.Equal("olesia.test@example.com", S.Members.Get(id)!.Email);
        var found = S.Members.Search(new MemberFilter { Name = "Перевірка Олеся", Gender = Gender.F, AgeFrom = 20, AgeTo = 35 });
        Assert.Contains(found, r => r.Id == id && r.Age == 28);
        S.Members.Delete(id);
        Assert.Null(S.Members.Get(id));
    }

    [Fact]
    public void Member_YoungerThan14_IsRejected()
    {
        var m = NewMember();
        m.BirthDate = new DateOnly(2015, 1, 1);
        var ex = Assert.Throws<ValidationException>(() => S.Members.Create(m));
        Assert.Contains("14 років", ex.Errors[nameof(Member.BirthDate)]);
    }

    [Fact]
    public void Member_InvalidFields_AllReported()
    {
        var m = new Member { LastName = "", FirstName = "Іван123", Phone = "123", Email = "x@", BirthDate = new DateOnly(2030, 1, 1), RegistrationDate = new DateOnly(2026, 12, 1) };
        var ex = Assert.Throws<ValidationException>(() => S.Members.Create(m));
        Assert.True(ex.Errors.Keys.ToHashSet().IsSupersetOf(["LastName", "FirstName", "Phone", "Email", "BirthDate"]));
    }

    [Fact]
    public void Member_DuplicatePhone_IsFieldError()
    {
        var existing = f.Scalar<string>("SELECT TOP 1 Phone FROM Members ORDER BY MemberId");
        var m = NewMember(); m.Phone = existing;
        var ex = Assert.Throws<ValidationException>(() => S.Members.Create(m));
        Assert.Contains("вже зареєстрований", ex.Errors[nameof(Member.Phone)]);
    }

    [Fact]
    public void Member_DeleteWithHistory_ShowsCounts()
    {
        var id = f.Scalar<int>("SELECT TOP 1 MemberId FROM Memberships ORDER BY MemberId");
        var ex = Assert.Throws<BusinessRuleException>(() => S.Members.Delete(id));
        Assert.Contains("абонемент", ex.Message);
        Assert.Contains("історію оплат", ex.Message);
    }

    [Fact]
    public void Member_Search_ByMembershipState_MatchesSql()
    {
        var without = S.Members.Search(new MemberFilter { Membership = MemberMembershipFilter.WithoutActive });
        var with = S.Members.Search(new MemberFilter { Membership = MemberMembershipFilter.WithActive });
        var total = f.Scalar<int>("SELECT COUNT(*) FROM Members");
        Assert.Equal(total, with.Count + without.Count);
        var sqlWith = f.Scalar<int>("""
            SELECT COUNT(*) FROM Members mb WHERE EXISTS (SELECT 1 FROM Memberships m WHERE m.MemberId = mb.MemberId AND m.Status = 'Active'
              AND '2026-12-05' BETWEEN m.StartDate AND m.EndDate
              AND NOT EXISTS (SELECT 1 FROM MembershipFreezes f WHERE f.MembershipId = m.MembershipId AND '2026-12-05' BETWEEN f.StartDate AND f.EndDate))
            """);
        Assert.Equal(sqlWith, with.Count);
        Assert.All(S.Members.Search(new MemberFilter { Membership = MemberMembershipFilter.WithDebt }), r => Assert.True(r.Debt > 0));
    }

    // ------------------------------------------------------------ Види занять
    [Fact]
    public void Activity_Crud()
    {
        var id = S.Activities.Create(new Activity { Name = "Тестова аеройога", Level = ActivityLevel.Beginner, Description = "Опис" });
        var a = S.Activities.Get(id)!;
        a.Level = ActivityLevel.Advanced;
        S.Activities.Update(a);
        Assert.Contains(S.Activities.Search(new ActivityFilter { Name = "аеройога", Level = ActivityLevel.Advanced }), r => r.Id == id);
        S.Activities.Delete(id);
        Assert.Null(S.Activities.Get(id));
    }

    [Fact]
    public void Activity_DuplicateName_And_DeleteUsed()
    {
        Assert.Throws<ValidationException>(() => S.Activities.Create(new Activity { Name = "Зумба", Level = ActivityLevel.All }));
        var ex = Assert.Throws<BusinessRuleException>(() => S.Activities.Delete(12));
        Assert.Contains("використовується в розкладі", ex.Message);
    }

    // ------------------------------------------------------------ Типи абонементів
    [Fact]
    public void MembershipType_Crud()
    {
        var id = S.Types.Create(new MembershipType { Name = "Тестовий двотижневий", DurationDays = 14, VisitsLimit = 6, Price = 600 });
        var t = S.Types.Get(id)!;
        t.Price = 650; t.VisitsLimit = null;
        S.Types.Update(t);
        Assert.Contains(S.Types.Search(new MembershipTypeFilter { Name = "двотижневий" }), r => r.Id == id && r.Visits == "без обмежень" && r.Price == 650);
        S.Types.Delete(id);
        Assert.Null(S.Types.Get(id));
    }

    [Fact]
    public void MembershipType_Invalid_And_DeleteSold()
    {
        var ex = Assert.Throws<ValidationException>(() => S.Types.Create(new MembershipType { Name = "X", DurationDays = 0, VisitsLimit = 0, Price = -5 }));
        Assert.True(ex.Errors.Keys.ToHashSet().IsSupersetOf(["DurationDays", "VisitsLimit", "Price"]));
        var del = Assert.Throws<BusinessRuleException>(() => S.Types.Delete(3));
        Assert.Contains("продано", del.Message);
    }
}
