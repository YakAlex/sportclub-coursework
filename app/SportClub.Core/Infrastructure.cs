using System.Text.RegularExpressions;
using SportClub.Data.Entities;

namespace SportClub.Core;

/// <summary>Джерело поточного часу (у тестах підміняється фіксованим).</summary>
public interface IClock
{
    DateTime Now { get; }
    DateOnly Today => DateOnly.FromDateTime(Now);
}

public sealed class SystemClock : IClock
{
    public DateTime Now => DateTime.Now;
}

public sealed class FixedClock(DateTime now) : IClock
{
    public DateTime Now { get; set; } = now;
}

/// <summary>Помилки введення, прив'язані до полів (ключ — назва властивості сутності).</summary>
public sealed class ValidationException(IReadOnlyDictionary<string, string> errors)
    : Exception(string.Join(Environment.NewLine, errors.Values))
{
    public IReadOnlyDictionary<string, string> Errors { get; } = errors;

    public ValidationException(string field, string message) : this(new Dictionary<string, string> { [field] = message }) { }
}

/// <summary>Порушення бізнес-правила або обмеження БД, зрозуміле користувачеві.</summary>
public sealed class BusinessRuleException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>Елемент випадного списку (ComboBox) для зовнішніх ключів.</summary>
public sealed record LookupItem(int Id, string Text)
{
    public override string ToString() => Text;
}

/// <summary>Накопичувач помилок валідації: перевіряє поля й наприкінці кидає ValidationException.</summary>
public sealed class Check
{
    private readonly Dictionary<string, string> _errors = new();

    public bool HasErrors => _errors.Count > 0;
    public IReadOnlyDictionary<string, string> Errors => _errors;

    public Check Add(string field, string message)
    {
        _errors.TryAdd(field, message);
        return this;
    }

    public Check That(bool condition, string field, string message) => condition ? this : Add(field, message);

    public Check Required(string field, string? value, string label) =>
        string.IsNullOrWhiteSpace(value) ? Add(field, $"Поле «{label}» обов'язкове.") : this;

    public Check MaxLength(string field, string? value, int max, string label) =>
        value is not null && value.Length > max ? Add(field, $"Поле «{label}» — не довше за {max} символів.") : this;

    public Check Name(string field, string? value, string label, bool required = true)
    {
        if (string.IsNullOrWhiteSpace(value))
            return required ? Required(field, value, label) : this;
        MaxLength(field, value, 50, label);
        return Rules.NameRegex.IsMatch(value) ? this
            : Add(field, $"Поле «{label}» може містити лише літери, апостроф, дефіс і пробіл.");
    }

    public Check Phone(string field, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return Add(field, "Поле «Телефон» обов'язкове.");
        return Rules.PhoneRegex.IsMatch(value) ? this : Add(field, "Телефон має бути у форматі +380XXXXXXXXX (12 цифр).");
    }

    public Check Email(string field, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return this;
        MaxLength(field, value, 100, "E-mail");
        return Rules.EmailRegex.IsMatch(value) ? this : Add(field, "Некоректна адреса електронної пошти (приклад: name@example.com).");
    }

    public Check Range(string field, decimal value, decimal min, decimal max, string label) =>
        value < min || value > max ? Add(field, $"Поле «{label}» має бути в межах від {min:0.##} до {max:0.##}.") : this;

    public void ThrowIfAny()
    {
        if (HasErrors) throw new ValidationException(new Dictionary<string, string>(_errors));
    }
}

/// <summary>Формати та нормалізація введення (спільні для UI та сервісів).</summary>
public static partial class Rules
{
    [GeneratedRegex(@"^[A-Za-zА-ЩЬЮЯҐЄІЇа-щьюяґєії'’ \-]+$")]
    public static partial Regex NameRegex { get; }

    [GeneratedRegex(@"^\+380\d{9}$")]
    public static partial Regex PhoneRegex { get; }

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    public static partial Regex EmailRegex { get; }

    /// <summary>«067 123-45-67», «(067)1234567», «380671234567» → «+380671234567».</summary>
    public static string NormalizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return "";
        if (phone.Any(ch => !char.IsDigit(ch) && " +-()".IndexOf(ch) < 0)) return phone.Trim();   // сторонні символи — лишаємо як є (не пройде перевірку)
        var plus = phone.TrimStart().StartsWith('+');
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        if (digits.Length == 10 && digits.StartsWith('0')) return "+38" + digits;
        if (digits.Length == 12 && digits.StartsWith("380")) return "+" + digits;
        return (plus ? "+" : "") + digits;
    }

    public static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    public static int Age(DateOnly birth, DateOnly on)
    {
        var age = on.Year - birth.Year;
        if (on < birth.AddYears(age)) age--;
        return age;
    }
}

/// <summary>Українські підписи для значень перелічень.</summary>
public static class Labels
{
    public static string Ua(this Gender g) => g == Gender.M ? "Чоловіча" : "Жіноча";

    public static string Ua(this ActivityLevel l) => l switch
    {
        ActivityLevel.Beginner => "Початковий",
        ActivityLevel.Intermediate => "Середній",
        ActivityLevel.Advanced => "Високий",
        _ => "Для всіх",
    };

    public static string Ua(this MembershipStatus s) => s == MembershipStatus.Active ? "Діючий" : "Скасований";

    public static string Ua(this PaymentMethod m) => m switch
    {
        PaymentMethod.Cash => "Готівка",
        PaymentMethod.Card => "Картка",
        _ => "Онлайн",
    };

    public static string Ua(this BookingStatus s) => s switch
    {
        BookingStatus.Booked => "Записаний",
        BookingStatus.Attended => "Відвідав",
        BookingStatus.NoShow => "Не прийшов",
        _ => "Скасовано",
    };

    public static string Ua(this MembershipState s) => s switch
    {
        MembershipState.Active => "Активний",
        MembershipState.Pending => "Очікує початку",
        MembershipState.Frozen => "Заморожений",
        MembershipState.Finished => "Завершений",
        _ => "Скасований",
    };

    private static readonly string[] Days = ["Нд", "Пн", "Вт", "Ср", "Чт", "Пт", "Сб"];
    private static readonly string[] Months = ["Січень", "Лютий", "Березень", "Квітень", "Травень", "Червень",
        "Липень", "Серпень", "Вересень", "Жовтень", "Листопад", "Грудень"];

    public static string DayShort(DayOfWeek d) => Days[(int)d];
    public static string Month(int month, int year) => $"{Months[month - 1]} {year}";

    /// <summary>Пари (значення, підпис) для випадних списків.</summary>
    public static IReadOnlyList<KeyValuePair<T, string>> Options<T>(Func<T, string> label) where T : struct, Enum =>
        Enum.GetValues<T>().Select(v => new KeyValuePair<T, string>(v, label(v))).ToList();
}

/// <summary>Обчислюваний стан абонемента на поточну дату.</summary>
public enum MembershipState { Active, Pending, Frozen, Finished, Cancelled }
