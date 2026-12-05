using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using SportClub.Core;
using SportClub.Core.Services;
using SportClub.WinForms.Forms;
using SportClub.WinForms.Pages;
using SportClub.WinForms.Ui;

namespace SportClub.WinForms;

/// <summary>
/// Режим скріншотів (--screenshots &lt;тека&gt;): застосунок сам проходить усі сторінки, форми, повідомлення
/// про помилки та звіти й зберігає PNG-знімки вікон. Жодних змін у БД не робиться: усі спроби збереження
/// навмисно містять помилки, а видалення завершується відмовою через зовнішній ключ.
/// </summary>
internal sealed class ScreenshotRunner(MainForm main, SportClubServices s, string dir)
{
    private readonly Queue<string> _dialogNames = new();
    private readonly StringBuilder _index = new();
    private int _counter;

    public void Run()
    {
        Directory.CreateDirectory(dir);
        foreach (var f in Directory.GetFiles(dir).Where(f => f.EndsWith(".png") || f.EndsWith(".sql") || f.EndsWith(".csv"))) File.Delete(f);
        Dialogs.Interceptor = OnDialog;
        main.TopMost = true;
        main.WindowState = FormWindowState.Normal;
        main.Size = new Size(1600, 840);
        main.Location = new Point(20, 20);
        try { Steps(); }
        catch (Exception ex) { _index.AppendLine("ПОМИЛКА: " + ex); }
        finally
        {
            Dialogs.Interceptor = null;
            File.WriteAllText(Path.Combine(dir, "index.txt"), _index.ToString(), Encoding.UTF8);
            main.Close();
        }
    }

    private void Steps()
    {
        // ---- головна
        main.ShowPage("dashboard");
        Shot(main, "dashboard", "Головна сторінка (дашборд)");

        // ---- клієнти
        var members = main.Page<MembersPage>("members");
        Shot(main, "members", "Сторінка «Клієнти»");
        var memberId = members.SelectedId() ?? 1;
        EditDemo(members.CreateForm(memberId), "member_form", "Форма редагування клієнта");
        EditDemo(members.CreateForm(null), "member_validation_ui", "Валідація на рівні інтерфейсу", f => f.FillDemoInvalid(), save: true);
        EditDemo(members.CreateForm(null), "member_validation_service", "Валідація на рівні сервісу (вік < 14 років)", f => ((MemberForm)f).FillDemoTooYoung(), save: true);
        members.ApplyDemoSearch(); members.RefreshData();
        Shot(main, "members_search", "Розширений пошук клієнтів (стать, вік, наявність абонемента)");

        // ---- абонементи
        var memberships = main.Page<MembershipsPage>("memberships");
        Shot(main, "memberships", "Сторінка «Абонементи»");
        EditDemo(new MembershipForm(s, null, memberId), "membership_form", "Продаж абонемента (ціна і дата закінчення підставляються з тарифу)", f => ((MembershipForm)f).SelectType(1));
        EditDemo(memberships.CreateForm(null), "membership_validation", "Помилки у формі продажу абонемента", f => f.FillDemoInvalid(), save: true);
        memberships.ApplyDemoSearch(); memberships.RefreshData();
        Shot(main, "memberships_search", "Пошук: активні абонементи з боргом");
        var debtor = memberships.SelectedId() ?? memberships.FindRow(r => r.Debt > 0)?.Id;

        // ---- оплати
        main.Page<PaymentsPage>("payments");
        Shot(main, "payments", "Сторінка «Оплати»");
        if (debtor is { } mid)
        {
            EditDemo(new PaymentForm(s, null, mid), "payment_form", "Прийняття оплати (показано залишок боргу)");
            EditDemo(new PaymentForm(s, null, mid), "payment_overpay", "Відмова: сума перевищує залишок", f => ((PaymentForm)f).SetAmount(99999), save: true);
        }

        // ---- заморожування
        main.Page<FreezesPage>("freezes");
        Shot(main, "freezes", "Сторінка «Заморожування»");
        var active = s.Memberships.Search(new MembershipFilter { State = MembershipState.Active }).FirstOrDefault();
        if (active is not null)
        {
            var today = s.Clock.Today;
            EditDemo(new FreezeForm(s, null, active.Id), "freeze_invalid", "Відмова: заморожування довше 30 днів",
                f => ((FreezeForm)f).SetPeriod(today.AddDays(1), today.AddDays(45)), save: true);
        }

        // ---- розклад
        var schedule = main.Page<SchedulePage>("schedule");
        Shot(main, "schedule", "Сторінка «Розклад занять»");
        var classId = schedule.SelectedId() ?? 1;
        EditDemo(schedule.CreateForm(classId), "schedule_form", "Форма заняття в розкладі");
        if (s.Schedule.LookupUpcoming().FirstOrDefault() is { } next && s.Schedule.Get(next.Id) is { } existing)
            EditDemo(schedule.CreateForm(null), "schedule_conflict", "Відмова: тренер і зал уже зайняті в цей час",
                f => ((ScheduleForm)f).FillConflict(existing), save: true);
        schedule.ApplyDemoSearch(); schedule.RefreshData();
        Shot(main, "schedule_search", "Пошук занять з вільними місцями на два тижні");

        // ---- бронювання
        var bookings = main.Page<BookingsPage>("bookings");
        Shot(main, "bookings", "Сторінка «Бронювання та відвідування»");
        var noMembership = s.Members.Search(new MemberFilter { Membership = MemberMembershipFilter.WithoutActive }).FirstOrDefault();
        var upcoming = s.Schedule.LookupUpcoming().FirstOrDefault(x => !x.Text.Contains("місць немає"));
        if (noMembership is not null && upcoming is not null)
            EditDemo(bookings.CreateForm(null), "booking_no_membership", "Відмова в записі: абонемент клієнта не дає права на відвідування",
                f => ((BookingForm)f).Select(noMembership.Id, upcoming.Id), save: true);

        // ---- довідники
        var trainers = main.Page<TrainersPage>("trainers");
        Shot(main, "trainers", "Довідник «Тренери» зі статистикою");
        EditDemo(trainers.CreateForm(trainers.SelectedId()), "trainer_validation", "Помилки у формі тренера", f => f.FillDemoInvalid(), save: true);

        var halls = main.Page<HallsPage>("halls");
        Shot(main, "halls", "Довідник «Зали»");
        EditDemo(halls.CreateForm(halls.SelectedId()), "hall_form", "Форма залу");
        if (halls.FindRow(r => r.Classes > 0) is { } hall)
        {
            _dialogNames.Enqueue("hall_delete_confirm|Підтвердження видалення");
            _dialogNames.Enqueue("hall_delete_fk|Відмова у видаленні: на зал посилаються заняття (FK)");
            halls.DeleteRow(hall);
            _dialogNames.Clear();
        }

        var activities = main.Page<ActivitiesPage>("activities");
        Shot(main, "activities", "Довідник «Види занять»");
        EditDemo(activities.CreateForm(activities.SelectedId()), "activity_duplicate", "Відмова: дубль назви (унікальний індекс)", f => f.FillDemoInvalid(), save: true);

        var types = main.Page<MembershipTypesPage>("types");
        Shot(main, "types", "Довідник «Типи абонементів»");
        EditDemo(types.CreateForm(null), "type_validation", "Помилки у формі типу абонемента", f => f.FillDemoInvalid(), save: true);

        // ---- звіти
        var reports = main.Page<ReportsPage>("reports");
        foreach (var r in reports.Catalog)
        {
            reports.Select(r.Key);
            reports.Execute();
            Shot(main, "report_" + r.Key, r.Title);
            if (reports.Result is { } res)
            {
                File.WriteAllText(Path.Combine(dir, $"sql_{r.Key}.sql"), res.Sql, Encoding.UTF8);
                File.WriteAllText(Path.Combine(dir, $"report_{r.Key}.csv"), ReportsPage.ToCsv(res.Table), new UTF8Encoding(true));
            }
            if (r.Key is "debts" or "revenue" or "inactive")
            {
                using var sql = reports.CreateSqlForm();
                if (sql is not null) ShowAndShot(sql, "sql_" + r.Key, "SQL-запит: " + r.Title);
            }
        }

        _dialogNames.Enqueue("hotkeys|Довідка: гарячі клавіші");
        main.ShowPage("dashboard");
        main.ShowHotkeys();
    }

    // ------------------------------------------------------------ форми та діалоги
    private void EditDemo(EditForm form, string name, string caption, Action<EditForm>? prepare = null, bool save = false)
    {
        using (form)
        {
            form.StartPosition = FormStartPosition.Manual;
            form.TopMost = true;
            form.Show(main);
            form.Location = Dialogs.Center(main, form);
            Pump();
            prepare?.Invoke(form);
            if (save)
            {
                _dialogNames.Enqueue(name + "|" + caption);
                var saved = form.TrySave();
                if (saved) _index.AppendLine($"УВАГА: {name} — дані збережено (не очікувалося)");
                if (_dialogNames.Count > 0) { _dialogNames.Clear(); Shot(form, name, caption); }   // помилки біля полів, без вікна повідомлення
            }
            else Shot(form, name, caption);
            form.Close();
        }
        Pump();
    }

    private void ShowAndShot(Form form, string name, string caption)
    {
        form.StartPosition = FormStartPosition.Manual;
        form.TopMost = true;
        form.Show(main);
        form.Location = Dialogs.Center(main, form);
        Shot(form, name, caption);
        form.Close();
        Pump();
    }

    private DialogResult OnDialog(Form dialog)
    {
        dialog.TopMost = true;
        var (name, caption) = _dialogNames.Count > 0 && _dialogNames.Dequeue().Split('|') is [var n, var c] ? (n, c) : ("dialog", dialog.Text);
        Shot(dialog, name, caption);
        return DialogResult.Yes;
    }

    // ------------------------------------------------------------ знімок вікна
    private void Shot(Form form, string name, string caption)
    {
        form.Activate();
        Pump();
        var file = Path.Combine(dir, $"{++_counter:00}_{name}.png");
        using var bmp = Capture(form);
        bmp.Save(file, ImageFormat.Png);
        _index.AppendLine($"{Path.GetFileName(file)}\t{caption}");
    }

    private static void Pump()
    {
        for (var i = 0; i < 6; i++) { Application.DoEvents(); Thread.Sleep(60); }
    }

    private static Bitmap Capture(Form f)
    {
        if (DwmGetWindowAttribute(f.Handle, DwmwaExtendedFrameBounds, out var r, Marshal.SizeOf<Rect>()) == 0 && r.Right > r.Left)
        {
            var rect = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
            var screen = Screen.FromHandle(f.Handle).Bounds;
            if (screen.Contains(rect))
            {
                var bmp = new Bitmap(rect.Width, rect.Height);
                using var g = Graphics.FromImage(bmp);
                g.CopyFromScreen(rect.Location, Point.Empty, rect.Size);
                return bmp;
            }
        }
        var fallback = new Bitmap(f.Width, f.Height);
        f.DrawToBitmap(fallback, new Rectangle(Point.Empty, f.Size));
        return fallback;
    }

    private const int DwmwaExtendedFrameBounds = 9;

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { public int Left, Top, Right, Bottom; }

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out Rect value, int size);
}
