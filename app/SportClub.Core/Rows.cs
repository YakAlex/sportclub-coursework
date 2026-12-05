using System.ComponentModel;
using SportClub.Data.Entities;

namespace SportClub.Core;

// Рядки для таблиць (DataGridView) і параметри пошуку.
// DisplayName задає заголовок стовпця українською; Browsable(false) приховує службові поля.

// ------------------------------------------------------------------ Клієнти
public enum MemberMembershipFilter { All, WithActive, WithoutActive, WithDebt }

public sealed class MemberFilter
{
    public string? Name { get; set; }
    public string? Phone { get; set; }
    public Gender? Gender { get; set; }
    public int? AgeFrom { get; set; }
    public int? AgeTo { get; set; }
    public MemberMembershipFilter Membership { get; set; }
}

public sealed record MemberRow(
    [property: DisplayName("№")] int Id,
    [property: DisplayName("ПІБ")] string FullName,
    [property: DisplayName("Дата народження")] DateOnly BirthDate,
    [property: DisplayName("Вік")] int Age,
    [property: DisplayName("Стать")] string Gender,
    [property: DisplayName("Телефон")] string Phone,
    [property: DisplayName("E-mail")] string? Email,
    [property: DisplayName("Дата реєстрації")] DateOnly RegistrationDate,
    [property: DisplayName("Чинний абонемент")] string ActiveMembership,
    [property: DisplayName("Борг, грн")] decimal Debt);

// ------------------------------------------------------------------ Тренери
public sealed class TrainerFilter
{
    public string? Name { get; set; }
    public string? Specialization { get; set; }
    public bool OnlyActive { get; set; }
}

public sealed record TrainerRow(
    [property: DisplayName("№")] int Id,
    [property: DisplayName("ПІБ")] string FullName,
    [property: DisplayName("Спеціалізація")] string Specialization,
    [property: DisplayName("Телефон")] string Phone,
    [property: DisplayName("E-mail")] string? Email,
    [property: DisplayName("Прийнятий")] DateOnly HireDate,
    [property: DisplayName("Зарплата, грн")] decimal Salary,
    [property: DisplayName("Працює")] string Active,
    [property: DisplayName("Занять усього")] int Classes,
    [property: DisplayName("Майбутніх")] int FutureClasses,
    [property: DisplayName("Заповненість, %")] decimal AvgFill);

// ------------------------------------------------------------------ Зали
public sealed class HallFilter
{
    public string? Name { get; set; }
    public int? MinCapacity { get; set; }
}

public sealed record HallRow(
    [property: DisplayName("№")] int Id,
    [property: DisplayName("Назва")] string Name,
    [property: DisplayName("Місткість, осіб")] int Capacity,
    [property: DisplayName("Площа, м²")] decimal Area,
    [property: DisplayName("Занять усього")] int Classes,
    [property: DisplayName("Майбутніх занять")] int FutureClasses);

// ------------------------------------------------------------------ Види занять
public sealed class ActivityFilter
{
    public string? Name { get; set; }
    public ActivityLevel? Level { get; set; }
}

public sealed record ActivityRow(
    [property: DisplayName("№")] int Id,
    [property: DisplayName("Назва")] string Name,
    [property: DisplayName("Рівень")] string Level,
    [property: DisplayName("Опис")] string? Description,
    [property: DisplayName("Занять усього")] int Classes,
    [property: DisplayName("Майбутніх")] int FutureClasses);

// ------------------------------------------------------------------ Типи абонементів
public sealed class MembershipTypeFilter
{
    public string? Name { get; set; }
    public bool OnlyActive { get; set; }
}

public sealed record MembershipTypeRow(
    [property: DisplayName("№")] int Id,
    [property: DisplayName("Назва")] string Name,
    [property: DisplayName("Тривалість, днів")] int DurationDays,
    [property: DisplayName("Відвідувань")] string Visits,
    [property: DisplayName("Ціна, грн")] decimal Price,
    [property: DisplayName("Ціна за день, грн")] decimal PricePerDay,
    [property: DisplayName("У продажу")] string Active,
    [property: DisplayName("Продано")] int Sold);

// ------------------------------------------------------------------ Абонементи
public sealed class MembershipFilter
{
    public string? Member { get; set; }
    public int? TypeId { get; set; }
    public MembershipState? State { get; set; }
    public bool OnlyWithDebt { get; set; }
}

public sealed record MembershipRow(
    [property: DisplayName("№")] int Id,
    [property: DisplayName("Клієнт")] string Member,
    [property: DisplayName("Телефон")] string Phone,
    [property: DisplayName("Тип абонемента")] string Type,
    [property: DisplayName("Початок")] DateOnly StartDate,
    [property: DisplayName("Кінець")] DateOnly EndDate,
    [property: DisplayName("Ціна, грн")] decimal Price,
    [property: DisplayName("Сплачено, грн")] decimal Paid,
    [property: DisplayName("Борг, грн")] decimal Debt,
    [property: DisplayName("Використано занять")] string Visits,
    [property: DisplayName("Заморожено, днів")] int FreezeDays,
    [property: DisplayName("Стан")] string State);

// ------------------------------------------------------------------ Заморожування
public sealed class FreezeFilter
{
    public string? Member { get; set; }
    public bool OnlyCurrentAndFuture { get; set; }
}

public sealed record FreezeRow(
    [property: DisplayName("№")] int Id,
    [property: DisplayName("Клієнт")] string Member,
    [property: DisplayName("Абонемент")] string Membership,
    [property: DisplayName("З")] DateOnly StartDate,
    [property: DisplayName("По")] DateOnly EndDate,
    [property: DisplayName("Днів")] int Days,
    [property: DisplayName("Причина")] string? Reason);

// ------------------------------------------------------------------ Оплати
public sealed class PaymentFilter
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public PaymentMethod? Method { get; set; }
    public string? Member { get; set; }
}

public sealed record PaymentRow(
    [property: DisplayName("№")] int Id,
    [property: DisplayName("Дата і час")] DateTime PaymentDate,
    [property: DisplayName("Клієнт")] string Member,
    [property: DisplayName("Абонемент")] string Membership,
    [property: DisplayName("Сума, грн")] decimal Amount,
    [property: DisplayName("Спосіб")] string Method);

// ------------------------------------------------------------------ Розклад
public sealed class ScheduleFilter
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public int? TrainerId { get; set; }
    public int? HallId { get; set; }
    public int? ActivityId { get; set; }
    public ActivityLevel? Level { get; set; }
    public bool OnlyWithFreePlaces { get; set; }
}

public sealed record ScheduleRow(
    [property: DisplayName("№")] int Id,
    [property: DisplayName("Дата")] DateOnly Date,
    [property: DisplayName("День")] string Day,
    [property: DisplayName("Час")] string Time,
    [property: DisplayName("Заняття")] string Activity,
    [property: DisplayName("Рівень")] string Level,
    [property: DisplayName("Тренер")] string Trainer,
    [property: DisplayName("Зал")] string Hall,
    [property: DisplayName("Місць")] int MaxParticipants,
    [property: DisplayName("Записано")] int Booked,
    [property: DisplayName("Вільно")] int Free);

// ------------------------------------------------------------------ Бронювання
public sealed class BookingFilter
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public string? Member { get; set; }
    public int? ActivityId { get; set; }
    public BookingStatus? Status { get; set; }
}

public sealed record BookingRow(
    [property: DisplayName("№")] int Id,
    [property: DisplayName("Заняття (дата і час)")] DateTime ClassTime,
    [property: DisplayName("Вид заняття")] string Activity,
    [property: DisplayName("Тренер")] string Trainer,
    [property: DisplayName("Зал")] string Hall,
    [property: DisplayName("Клієнт")] string Member,
    [property: DisplayName("Телефон")] string Phone,
    [property: DisplayName("Статус")] string Status,
    [property: DisplayName("Записався")] DateTime BookedAt);
