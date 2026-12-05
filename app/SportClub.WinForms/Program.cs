using System.Globalization;
using SportClub.Core;
using SportClub.Core.Services;
using SportClub.Data;
using SportClub.WinForms.Ui;

namespace SportClub.WinForms;

internal static class Program
{
    /// <summary>
    /// Точка входу. Аргументи командного рядка:
    ///   --screenshots &lt;тека&gt;  — автоматично пройти всі екрани й зберегти знімки (для пояснювальної записки);
    ///   --date yyyy-MM-ddTHH:mm — зафіксувати «поточний» час (за замовчуванням у режимі скріншотів — 05.12.2026 11:00).
    /// </summary>
    [STAThread]
    private static int Main(string[] args)
    {
        var culture = CultureInfo.GetCultureInfo("uk-UA");
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = culture;
        Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = culture;

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => HandleFatal(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => { if (e.ExceptionObject is Exception ex) HandleFatal(ex); };
        ApplicationConfiguration.Initialize();

        var screenshots = Arg(args, "--screenshots");
        var date = Arg(args, "--date");
        IClock clock = date is not null
            ? new FixedClock(DateTime.Parse(date, CultureInfo.InvariantCulture))
            : screenshots is not null ? new FixedClock(new DateTime(2026, 12, 5, 11, 0, 0)) : new SystemClock();

        var services = new SportClubServices(new SportClubDb(SportClubDb.ResolveConnectionString()), clock);
        if (services.CheckConnection() is { } problem)
        {
            Dialogs.Error(null, problem + Environment.NewLine + Environment.NewLine +
                "Рядок підключення можна змінити у файлі appsettings.json або змінною середовища SPORTCLUB_DB.", "Немає підключення до бази даних");
            return 1;
        }

        using var main = new MainForm(services);
        if (screenshots is not null)
        {
            var runner = new ScreenshotRunner(main, services, Path.GetFullPath(screenshots));
            main.Shown += (_, _) => main.BeginInvoke(runner.Run);
        }
        Application.Run(main);
        return 0;
    }

    private static string? Arg(string[] args, string name)
    {
        var i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }

    /// <summary>Непередбачена помилка: запис у журнал і зрозуміле повідомлення замість аварійного завершення.</summary>
    private static void HandleFatal(Exception ex)
    {
        var message = ex is BusinessRuleException or ValidationException ? ex.Message
            : DbErrors.FindSql(ex) is not null ? DbErrors.Translate(ex).Message
            : "Сталася непередбачена помилка: " + ex.Message;
        try
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SportClub", "logs");
            Directory.CreateDirectory(dir);
            var file = Path.Combine(dir, "errors.log");
            File.AppendAllText(file, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}{Environment.NewLine}{Environment.NewLine}");
            message += Environment.NewLine + Environment.NewLine + "Подробиці записано в журнал: " + file;
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        Dialogs.Error(Form.ActiveForm, message, "Помилка застосунку");
    }
}
