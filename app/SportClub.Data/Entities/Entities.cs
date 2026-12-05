namespace SportClub.Data.Entities;

// Сутності предметної області «Спортивний клуб».
// Кожен клас відповідає таблиці БД SportClubKR (database-first: схему створює SQL-скрипт,
// а відображення таблиць і обмежень описано у SportClubContext через Fluent API).

/// <summary>Стать клієнта: зберігається в БД як CHAR(1) 'M' / 'F'.</summary>
public enum Gender { M, F }

/// <summary>Рівень складності заняття (Activities.Level).</summary>
public enum ActivityLevel { Beginner, Intermediate, Advanced, All }

/// <summary>Збережений стан абонемента (Memberships.Status). Інші стани обчислюються з дат.</summary>
public enum MembershipStatus { Active, Cancelled }

/// <summary>Спосіб оплати (Payments.Method).</summary>
public enum PaymentMethod { Cash, Card, Online }

/// <summary>Статус запису на заняття (Bookings.Status).</summary>
public enum BookingStatus { Booked, Attended, NoShow, Cancelled }

/// <summary>Зал клубу.</summary>
public class Hall
{
    public int HallId { get; set; }
    public string Name { get; set; } = "";
    public int Capacity { get; set; }
    public decimal AreaSqM { get; set; }

    public ICollection<ScheduleEntry> Classes { get; set; } = new List<ScheduleEntry>();
}

/// <summary>Тренер.</summary>
public class Trainer
{
    public int TrainerId { get; set; }
    public string LastName { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string? MiddleName { get; set; }
    public string Phone { get; set; } = "";
    public string? Email { get; set; }
    public string Specialization { get; set; } = "";
    public DateOnly HireDate { get; set; }
    public decimal Salary { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<ScheduleEntry> Classes { get; set; } = new List<ScheduleEntry>();
}

/// <summary>Клієнт (член клубу).</summary>
public class Member
{
    public int MemberId { get; set; }
    public string LastName { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string? MiddleName { get; set; }
    public DateOnly BirthDate { get; set; }
    public Gender Gender { get; set; }
    public string Phone { get; set; } = "";
    public string? Email { get; set; }
    public DateOnly RegistrationDate { get; set; }

    public ICollection<Membership> Memberships { get; set; } = new List<Membership>();
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}

/// <summary>Тип абонемента (тариф).</summary>
public class MembershipType
{
    public int TypeId { get; set; }
    public string Name { get; set; } = "";
    public int DurationDays { get; set; }
    /// <summary>Ліміт відвідувань; null — безлімітний абонемент.</summary>
    public int? VisitsLimit { get; set; }
    public decimal Price { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Membership> Memberships { get; set; } = new List<Membership>();
}

/// <summary>Абонемент, проданий клієнтові.</summary>
public class Membership
{
    public int MembershipId { get; set; }
    public int MemberId { get; set; }
    public int TypeId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    /// <summary>Ціна на момент продажу.</summary>
    public decimal Price { get; set; }
    public MembershipStatus Status { get; set; } = MembershipStatus.Active;
    public DateTime CreatedAt { get; set; }

    public Member Member { get; set; } = null!;
    public MembershipType Type { get; set; } = null!;
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public ICollection<MembershipFreeze> Freezes { get; set; } = new List<MembershipFreeze>();
}

/// <summary>Період заморожування абонемента.</summary>
public class MembershipFreeze
{
    public int FreezeId { get; set; }
    public int MembershipId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public string? Reason { get; set; }

    public Membership Membership { get; set; } = null!;
}

/// <summary>Оплата абонемента.</summary>
public class Payment
{
    public int PaymentId { get; set; }
    public int MembershipId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public PaymentMethod Method { get; set; } = PaymentMethod.Card;

    public Membership Membership { get; set; } = null!;
}

/// <summary>Вид групового заняття.</summary>
public class Activity
{
    public int ActivityId { get; set; }
    public string Name { get; set; } = "";
    public ActivityLevel Level { get; set; } = ActivityLevel.All;
    public string? Description { get; set; }

    public ICollection<ScheduleEntry> Classes { get; set; } = new List<ScheduleEntry>();
}

/// <summary>Заняття в розкладі (таблиця Schedule).</summary>
public class ScheduleEntry
{
    public int ScheduleId { get; set; }
    public int ActivityId { get; set; }
    public int TrainerId { get; set; }
    public int HallId { get; set; }
    public DateTime StartTime { get; set; }
    public int DurationMin { get; set; }
    public int MaxParticipants { get; set; }

    public Activity Activity { get; set; } = null!;
    public Trainer Trainer { get; set; } = null!;
    public Hall Hall { get; set; } = null!;
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    public DateTime EndTime => StartTime.AddMinutes(DurationMin);
}

/// <summary>Запис клієнта на заняття та факт відвідування.</summary>
public class Booking
{
    public int BookingId { get; set; }
    public int ScheduleId { get; set; }
    public int MemberId { get; set; }
    public DateTime BookedAt { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Booked;

    public ScheduleEntry Schedule { get; set; } = null!;
    public Member Member { get; set; } = null!;
}

// ------------------------------------------------------------------
// Представлення (VIEW) БД — відображаються як сутності без ключа (keyless)
// ------------------------------------------------------------------

/// <summary>Рядок представлення vw_ScheduleDetails.</summary>
public class ScheduleDetailsView
{
    public int ScheduleId { get; set; }
    public int ActivityId { get; set; }
    public int TrainerId { get; set; }
    public int HallId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string Activity { get; set; } = "";
    public ActivityLevel Level { get; set; }
    public string Trainer { get; set; } = "";
    public string Hall { get; set; } = "";
    public int DurationMin { get; set; }
    public int MaxParticipants { get; set; }
    public int Booked { get; set; }
    public int FreePlaces { get; set; }
    public int Attended { get; set; }
    public int NoShow { get; set; }
}

/// <summary>Рядок представлення vw_MembershipBalance.</summary>
public class MembershipBalanceView
{
    public int MembershipId { get; set; }
    public int MemberId { get; set; }
    public string Member { get; set; } = "";
    public string Phone { get; set; } = "";
    public string TypeName { get; set; } = "";
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal Price { get; set; }
    public decimal Paid { get; set; }
    public decimal Debt { get; set; }
    public int FreezeDays { get; set; }
    public int? VisitsLimit { get; set; }
    public int VisitsUsed { get; set; }
    public string State { get; set; } = "";
}

/// <summary>Рядок представлення vw_TrainerStats.</summary>
public class TrainerStatsView
{
    public int TrainerId { get; set; }
    public string Trainer { get; set; } = "";
    public string Specialization { get; set; } = "";
    public int Classes { get; set; }
    public int Bookings { get; set; }
    public int Attended { get; set; }
    public decimal AvgFillPct { get; set; }
    public decimal AttendancePct { get; set; }
}
