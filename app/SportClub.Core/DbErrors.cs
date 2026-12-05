using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace SportClub.Core;

/// <summary>
/// Перетворення помилок SQL Server на зрозумілі українські повідомлення (третій рівень валідації).
///  2627 / 2601 — порушення UNIQUE (обмеження або унікального індексу);
///  547         — порушення CHECK або FOREIGN KEY (вставка з неіснуючим посиланням чи видалення запису, на який посилаються);
///  515         — NULL у стовпці NOT NULL;
///  50001–50032 — помилки тригерів і процедур (THROW з українським текстом).
/// </summary>
public static partial class DbErrors
{
    /// <summary>Унікальні обмеження: поле форми і текст.</summary>
    private static readonly Dictionary<string, (string Field, string Message)> Unique = new(StringComparer.OrdinalIgnoreCase)
    {
        ["UQ_Members_Phone"] = ("Phone", "Клієнт з таким номером телефону вже зареєстрований."),
        ["UQ_Members_Email"] = ("Email", "Клієнт з такою електронною поштою вже зареєстрований."),
        ["UQ_Trainers_Phone"] = ("Phone", "Тренер з таким номером телефону вже є в базі."),
        ["UQ_Trainers_Email"] = ("Email", "Тренер з такою електронною поштою вже є в базі."),
        ["UQ_Halls_Name"] = ("Name", "Зал з такою назвою вже існує."),
        ["UQ_Activities_Name"] = ("Name", "Вид заняття з такою назвою вже існує."),
        ["UQ_MembershipTypes_Name"] = ("Name", "Тип абонемента з такою назвою вже існує."),
        ["UQ_Memberships_Member_Start"] = ("StartDate", "У клієнта вже є абонемент з такою датою початку."),
        ["UQ_Schedule_Hall_Time"] = ("StartTime", "У цьому залі на цей час уже заплановано заняття."),
        ["UQ_Schedule_Trainer_Time"] = ("StartTime", "Тренер на цей час уже має заняття."),
        ["UQ_Bookings_Schedule_Member"] = ("MemberId", "Клієнт уже записаний на це заняття."),
    };

    /// <summary>CHECK-обмеження.</summary>
    private static readonly Dictionary<string, string> Checks = new(StringComparer.OrdinalIgnoreCase)
    {
        ["CK_Halls_Capacity"] = "Місткість залу має бути від 1 до 200 осіб.",
        ["CK_Halls_Area"] = "Площа залу має бути більшою за 0 і не більшою за 5000 м².",
        ["CK_Trainers_Salary"] = "Зарплата тренера має бути від 8 000 до 200 000 грн.",
        ["CK_Trainers_Phone"] = "Телефон має бути у форматі +380XXXXXXXXX.",
        ["CK_Trainers_Email"] = "Некоректна адреса електронної пошти.",
        ["CK_Trainers_HireDate"] = "Дата прийому на роботу не може бути раніше 1990 року.",
        ["CK_Members_Gender"] = "Стать може бути лише «Чоловіча» або «Жіноча».",
        ["CK_Members_Phone"] = "Телефон має бути у форматі +380XXXXXXXXX.",
        ["CK_Members_Email"] = "Некоректна адреса електронної пошти.",
        ["CK_Members_BirthDate"] = "Некоректна дата народження.",
        ["CK_Members_Age"] = "Клієнт має бути не молодшим за 14 років на дату реєстрації.",
        ["CK_MembershipTypes_Duration"] = "Тривалість абонемента — від 1 до 730 днів.",
        ["CK_MembershipTypes_Visits"] = "Ліміт відвідувань — від 1 до 500 (або без обмежень).",
        ["CK_MembershipTypes_Price"] = "Ціна має бути від 0 до 100 000 грн.",
        ["CK_Memberships_Price"] = "Ціна абонемента має бути від 0 до 100 000 грн.",
        ["CK_Memberships_Status"] = "Недопустимий статус абонемента.",
        ["CK_Memberships_Dates"] = "Дата закінчення абонемента має бути пізнішою за дату початку.",
        ["CK_MembershipFreezes_Dates"] = "Дата закінчення заморожування не може бути раніше за дату початку.",
        ["CK_MembershipFreezes_Length"] = "Одне заморожування — не довше за 30 днів.",
        ["CK_Payments_Amount"] = "Сума оплати має бути більшою за 0.",
        ["CK_Payments_Method"] = "Недопустимий спосіб оплати.",
        ["CK_Activities_Level"] = "Недопустимий рівень складності.",
        ["CK_Schedule_Duration"] = "Тривалість заняття — від 30 до 180 хвилин.",
        ["CK_Schedule_MaxParticipants"] = "Ліміт учасників — від 1 до 200.",
        ["CK_Schedule_StartTime"] = "Заняття може починатися лише з 06:00 до 22:00.",
        ["CK_Bookings_Status"] = "Недопустимий статус запису.",
    };

    /// <summary>Назви таблиць для повідомлень про FK.</summary>
    private static readonly Dictionary<string, string> Tables = new(StringComparer.OrdinalIgnoreCase)
    {
        ["dbo.Schedule"] = "розклад занять", ["dbo.Memberships"] = "абонементи", ["dbo.Payments"] = "оплати",
        ["dbo.Bookings"] = "записи на заняття", ["dbo.MembershipFreezes"] = "заморожування",
        ["dbo.Members"] = "клієнти", ["dbo.Trainers"] = "тренери", ["dbo.Halls"] = "зали",
        ["dbo.Activities"] = "види занять", ["dbo.MembershipTypes"] = "типи абонементів",
    };

    [GeneratedRegex("""(?:constraint|index) ["']([^"']+)["']""", RegexOptions.IgnoreCase)]
    private static partial Regex ConstraintName { get; }

    [GeneratedRegex("""table "([^"]+)""", RegexOptions.IgnoreCase)]
    private static partial Regex TableName { get; }

    public static SqlException? FindSql(Exception ex)
    {
        for (var e = ex; e is not null; e = e.InnerException)
            if (e is SqlException s) return s;
        return null;
    }

    /// <summary>Чи є виняток порушенням зовнішнього ключа під час видалення.</summary>
    public static bool IsDeleteConflict(Exception ex) =>
        FindSql(ex) is { Number: 547 } s && s.Message.Contains("REFERENCE constraint", StringComparison.OrdinalIgnoreCase);

    /// <summary>Перетворює виняток доступу до даних на ValidationException або BusinessRuleException.</summary>
    public static Exception Translate(Exception ex)
    {
        if (ex is ValidationException or BusinessRuleException) return ex;
        if (ex is DbUpdateConcurrencyException)
            return new BusinessRuleException("Запис змінив або видалив інший користувач. Оновіть список і повторіть дію.", ex);

        var sql = FindSql(ex);
        if (sql is null) return new BusinessRuleException("Помилка збереження даних: " + (ex.InnerException ?? ex).Message, ex);

        var name = ConstraintName.Match(sql.Message) is { Success: true } m ? m.Groups[1].Value : "";
        switch (sql.Number)
        {
            case 2627 or 2601:
                return Unique.TryGetValue(name, out var u)
                    ? new ValidationException(u.Field, u.Message)
                    : new BusinessRuleException("Такий запис уже існує (порушено унікальність даних).", ex);
            case 547 when sql.Message.Contains("CHECK constraint", StringComparison.OrdinalIgnoreCase):
                return new BusinessRuleException(Checks.TryGetValue(name, out var c) ? c : $"Дані не пройшли перевірку БД ({name}).", ex);
            case 547 when sql.Message.Contains("REFERENCE constraint", StringComparison.OrdinalIgnoreCase):
                var table = TableName.Match(sql.Message) is { Success: true } t && Tables.TryGetValue(t.Groups[1].Value, out var tt) ? tt : "інші таблиці";
                return new BusinessRuleException($"Запис неможливо видалити: на нього посилаються пов'язані дані ({table}).", ex);
            case 547:
                return new BusinessRuleException("Пов'язаний запис не знайдено — можливо, його вже видалено. Оновіть дані.", ex);
            case 515:
                return new BusinessRuleException("Не заповнено обов'язкове поле.", ex);
            case >= 50000:
                return new BusinessRuleException(sql.Message, ex);   // текст з тригера / процедури
            case -2:
                return new BusinessRuleException("Сервер БД не відповів вчасно (тайм-аут). Повторіть спробу.", ex);
            case 2 or 53 or -1 or 4060 or 18456:
                return new BusinessRuleException("Немає з'єднання з сервером бази даних. Перевірте, що SQL Server запущено і БД SportClubKR створено (db\\reset_db.cmd).", ex);
            default:
                return new BusinessRuleException($"Помилка бази даних ({sql.Number}): {sql.Message}", ex);
        }
    }
}
