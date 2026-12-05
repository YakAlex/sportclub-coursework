using SportClub.Core.Services;
using SportClub.WinForms.Ui;

namespace SportClub.WinForms.Pages;

/// <summary>Головна сторінка: ключові показники, заняття сьогодні та два графіки.</summary>
public sealed class DashboardPage : PageBase
{
    private readonly Label _date;
    private readonly FlowLayoutPanel _cards;
    private readonly DataGridView _today;
    private readonly BarChart _revenue, _activities;

    public DashboardPage(SportClubServices s) : base(s, "Головна")
    {
        var header = new Label { Text = "Огляд роботи спортивного клубу", Font = Theme.Title, ForeColor = Theme.Primary, AutoSize = true, Dock = DockStyle.Top };
        _date = new Label { AutoSize = true, Dock = DockStyle.Top, ForeColor = Theme.Muted, Padding = new Padding(0, 2, 0, 8) };
        _cards = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, Padding = new Padding(0, 0, 0, 8) };

        _today = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleGrid(_today);
        _today.DataBindingComplete += (_, _) => { Theme.FormatColumns(_today, "Заняття"); ColorToday(); };
        var todayBox = new GroupBox { Text = "Заняття сьогодні", Dock = DockStyle.Fill, ForeColor = Theme.Primary, Padding = new Padding(8) };
        todayBox.Controls.Add(_today);

        _revenue = new BarChart { Dock = DockStyle.Fill, Title = "Надходження оплат за 6 місяців, грн", ValueFormat = "N0", Margin = new Padding(0, 0, 0, 8) };
        _activities = new BarChart { Dock = DockStyle.Fill, Title = "Популярні заняття за 30 днів (відвідування)", ValueFormat = "N0", BarColor = Color.FromArgb(84, 160, 110) };

        var charts = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Padding = new Padding(8, 6, 0, 0) };
        charts.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        charts.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        charts.Controls.Add(Framed(_revenue), 0, 0);
        charts.Controls.Add(Framed(_activities), 0, 1);

        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        body.Controls.Add(todayBox, 0, 0);
        body.Controls.Add(charts, 1, 0);

        Controls.Add(body);
        Controls.Add(_cards);
        Controls.Add(_date);
        Controls.Add(header);
    }

    private static Control Framed(Control c)
    {
        var p = new Panel { Dock = DockStyle.Fill, Padding = new Padding(1), BackColor = Color.FromArgb(210, 218, 228), Margin = new Padding(0, 0, 0, 8) };
        p.Controls.Add(c);
        return p;
    }

    public override void RefreshData()
    {
        var d = S.Dashboard.Load();
        var today = S.Clock.Today;
        _date.Text = $"Сьогодні {today:dddd, d MMMM yyyy} р.   Дані оновлено о {S.Clock.Now:HH:mm}.";

        _cards.SuspendLayout();
        _cards.Controls.Clear();
        AddCard("Клієнтів у базі", d.Members.ToString("N0"), Theme.Primary);
        AddCard("Чинних абонементів", d.ActiveMemberships.ToString("N0"), Theme.Ok);
        AddCard("Занять сьогодні", $"{d.ClassesToday}", Theme.Accent, $"записів: {d.BookingsToday}");
        AddCard("Надходження за місяць", $"{d.RevenueMonth:N0} грн", Theme.Primary);
        AddCard("Сума боргів", $"{d.DebtTotal:N0} грн", Theme.ErrorText);
        AddCard("Спливають за 7 днів", $"{d.ExpiringWeek}", Color.DarkOrange, "абонементів");
        _cards.ResumeLayout();

        _today.DataSource = d.Today.Select(c => new
        {
            Час = $"{c.Start:HH:mm}–{c.End:HH:mm}",
            Заняття = c.Activity,
            Тренер = ShortName(c.Trainer),
            Зал = c.Hall,
            Записано = $"{c.Booked} / {c.Max}",
            Стан = c.End <= S.Clock.Now ? "завершено" : c.Start <= S.Clock.Now ? "триває" : c.Booked >= c.Max ? "місць немає" : "очікується",
        }).ToList();

        _revenue.Data = d.RevenueByMonth;
        _activities.Data = d.TopActivities;
        SetStatus($"Занять сьогодні: {d.ClassesToday}, записів: {d.BookingsToday}.");
    }

    private static string ShortName(string fullName) =>
        fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries) is [var last, var first, ..] ? $"{last} {first[0]}." : fullName;

    private void ColorToday()
    {
        foreach (DataGridViewRow r in _today.Rows)
        {
            var state = r.Cells["Стан"].Value as string;
            r.Cells["Стан"].Style.ForeColor = state switch { "триває" => Theme.Ok, "завершено" => Theme.Muted, "місць немає" => Theme.ErrorText, _ => Theme.Accent };
            r.Cells["Стан"].Style.Font = Theme.Bold;
        }
        _today.ClearSelection();
    }

    private void AddCard(string caption, string value, Color color, string? note = null)
    {
        var card = new Panel { Width = 172, Height = 86, BackColor = Color.White, Margin = new Padding(0, 0, 10, 8) };
        card.Paint += (_, e) =>
        {
            using var strip = new SolidBrush(color);
            e.Graphics.FillRectangle(strip, 0, 0, 5, card.Height);
            using var border = new Pen(Color.FromArgb(215, 222, 232));
            e.Graphics.DrawRectangle(border, 0, 0, card.Width - 1, card.Height - 1);
        };
        card.Controls.Add(new Label { Text = caption, Font = Theme.Small, ForeColor = Theme.Muted, Location = new Point(16, 10), AutoSize = true });
        card.Controls.Add(new Label { Text = value, Font = new Font("Segoe UI Semibold", 17f), ForeColor = color, Location = new Point(14, 28), AutoSize = true });
        if (note is not null) card.Controls.Add(new Label { Text = note, Font = Theme.Small, ForeColor = Theme.Muted, Location = new Point(16, 62), AutoSize = true });
        _cards.Controls.Add(card);
    }
}
