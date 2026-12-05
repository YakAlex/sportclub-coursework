using SportClub.Core.Services;
using SportClub.WinForms.Pages;
using SportClub.WinForms.Ui;

namespace SportClub.WinForms;

/// <summary>Головне вікно: бічне меню з групами розділів, заголовок, область сторінки і рядок стану.</summary>
public sealed class MainForm : Form
{
    private sealed record PageDef(string Group, string Key, string Title, Keys Shortcut, Func<PageBase> Create);

    private readonly SportClubServices _s;
    private readonly List<PageDef> _defs;
    private readonly Dictionary<string, PageBase> _pages = new();
    private readonly Dictionary<string, Button> _nav = new();
    private readonly Panel _content;
    private readonly Label _pageTitle;
    private readonly ToolStripStatusLabel _status, _db, _clock;
    private PageBase? _current;

    public MainForm(SportClubServices s)
    {
        _s = s;
        Text = "Спортивний клуб — облік клієнтів, абонементів і занять";
        Font = Theme.Base;
        BackColor = Theme.Background;
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1440, 900);
        MinimumSize = new Size(1100, 700);
        KeyPreview = true;

        _defs =
        [
            new("Огляд", "dashboard", "Головна", Keys.Control | Keys.D1, () => new DashboardPage(s)),
            new("Клієнти та продажі", "members", "Клієнти", Keys.Control | Keys.D2, () => new MembersPage(s)),
            new("Клієнти та продажі", "memberships", "Абонементи", Keys.Control | Keys.D3, () => new MembershipsPage(s)),
            new("Клієнти та продажі", "payments", "Оплати", Keys.Control | Keys.D4, () => new PaymentsPage(s)),
            new("Клієнти та продажі", "freezes", "Заморожування", Keys.None, () => new FreezesPage(s)),
            new("Заняття", "schedule", "Розклад", Keys.Control | Keys.D5, () => new SchedulePage(s)),
            new("Заняття", "bookings", "Бронювання", Keys.Control | Keys.D6, () => new BookingsPage(s)),
            new("Довідники", "trainers", "Тренери", Keys.None, () => new TrainersPage(s)),
            new("Довідники", "halls", "Зали", Keys.None, () => new HallsPage(s)),
            new("Довідники", "activities", "Види занять", Keys.None, () => new ActivitiesPage(s)),
            new("Довідники", "types", "Типи абонементів", Keys.None, () => new MembershipTypesPage(s)),
            new("Аналітика", "reports", "Запити та звіти", Keys.Control | Keys.D7, () => new ReportsPage(s)),
        ];

        // ---- бічне меню
        var sidebar = new FlowLayoutPanel { Dock = DockStyle.Left, Width = 220, BackColor = Theme.Sidebar, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(0, 6, 0, 0) };
        sidebar.Controls.Add(new Label { Text = "СПОРТИВНИЙ\nКЛУБ", Font = new Font("Segoe UI Semibold", 15f), ForeColor = Color.White, AutoSize = false, Size = new Size(220, 64), TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(18, 0, 0, 0), Margin = new Padding(0, 0, 0, 6) });
        string? group = null;
        foreach (var d in _defs)
        {
            if (d.Group != group)
            {
                group = d.Group;
                sidebar.Controls.Add(new Label { Text = group.ToUpperInvariant(), Font = Theme.Small, ForeColor = Color.FromArgb(150, 175, 205), AutoSize = false, Size = new Size(220, 26), TextAlign = ContentAlignment.BottomLeft, Padding = new Padding(18, 0, 0, 2), Margin = new Padding(0, 6, 0, 0) });
            }
            var b = new Button
            {
                Text = d.Title, Tag = d.Key, Size = new Size(220, 36), FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = Theme.Sidebar,
                TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(22, 0, 0, 0), Margin = new Padding(0), Cursor = Cursors.Hand, Font = Theme.Base, TabStop = false,
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Theme.SidebarHover;
            b.Click += (_, _) => ShowPage(d.Key);
            sidebar.Controls.Add(b);
            _nav[d.Key] = b;
        }

        // ---- заголовок
        var header = new Panel { Dock = DockStyle.Top, Height = 46, BackColor = Color.White };
        header.Paint += (_, e) => { using var p = new Pen(Color.FromArgb(215, 222, 232)); e.Graphics.DrawLine(p, 0, header.Height - 1, header.Width, header.Height - 1); };
        _pageTitle = new Label { Dock = DockStyle.Fill, Font = Theme.Subtitle, ForeColor = Theme.Primary, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(16, 0, 0, 0) };
        var user = new Label { Dock = DockStyle.Right, Width = 360, TextAlign = ContentAlignment.MiddleRight, ForeColor = Theme.Muted, Padding = new Padding(0, 0, 16, 0), Text = $"Адміністратор   •   {s.Clock.Today:dd.MM.yyyy}" };
        header.Controls.Add(_pageTitle);
        header.Controls.Add(user);

        _content = new Panel { Dock = DockStyle.Fill };

        // ---- меню
        var menu = new MenuStrip { BackColor = Color.White };
        var file = new ToolStripMenuItem("&Файл");
        file.DropDownItems.Add(new ToolStripMenuItem("Оновити дані", null, (_, _) => _current?.RefreshData(), Keys.F5) { ShortcutKeyDisplayString = "F5" });
        file.DropDownItems.Add(new ToolStripSeparator());
        file.DropDownItems.Add(new ToolStripMenuItem("Вихід", null, (_, _) => Close(), Keys.Alt | Keys.F4));
        var go = new ToolStripMenuItem("&Розділи");
        group = null;
        foreach (var d in _defs)
        {
            if (group is not null && d.Group != group) go.DropDownItems.Add(new ToolStripSeparator());
            group = d.Group;
            go.DropDownItems.Add(new ToolStripMenuItem(d.Title, null, (_, _) => ShowPage(d.Key), d.Shortcut));
        }
        var help = new ToolStripMenuItem("&Довідка");
        help.DropDownItems.Add(new ToolStripMenuItem("Гарячі клавіші", null, (_, _) => ShowHotkeys(), Keys.F1));
        help.DropDownItems.Add(new ToolStripMenuItem("Про програму", null, (_, _) => ShowAbout()));
        menu.Items.AddRange([file, go, help]);
        MainMenuStrip = menu;

        // ---- рядок стану
        var statusStrip = new StatusStrip { BackColor = Color.White, SizingGrip = false };
        _status = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
        _db = new ToolStripStatusLabel { Text = "БД: " + DescribeDb(), ForeColor = Theme.Muted, BorderSides = ToolStripStatusLabelBorderSides.Left };
        _clock = new ToolStripStatusLabel { Text = s.Clock.Now.ToString("dd.MM.yyyy HH:mm"), ForeColor = Theme.Muted, BorderSides = ToolStripStatusLabelBorderSides.Left };
        statusStrip.Items.AddRange([_status, _db, _clock]);

        Controls.Add(_content);
        Controls.Add(header);
        Controls.Add(sidebar);
        Controls.Add(menu);
        Controls.Add(statusStrip);

        Load += (_, _) => ShowPage("dashboard");
    }

    private string DescribeDb()
    {
        var b = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(_s.Db.ConnectionString);
        return $"{b.InitialCatalog} на {b.DataSource}";
    }

    public PageBase CurrentPage => _current!;

    public IEnumerable<(string Key, string Title)> PageList => _defs.Select(d => (d.Key, d.Title));

    /// <summary>Перехід до сторінки; сторінки створюються при першому відкритті й далі зберігаються.</summary>
    public PageBase ShowPage(string key)
    {
        var def = _defs.First(d => d.Key == key);
        if (!_pages.TryGetValue(key, out var page))
        {
            page = def.Create();
            page.StatusChanged += t => _status.Text = t;
            _pages[key] = page;
            _content.Controls.Add(page);
            page.RefreshData();
        }
        else if (page != _current) page.RefreshData();

        foreach (var (k, b) in _nav)
        {
            b.BackColor = k == key ? Theme.Accent : Theme.Sidebar;
            b.Font = k == key ? Theme.Bold : Theme.Base;
        }
        page.Visible = true;
        page.BringToFront();
        foreach (var other in _pages.Values.Where(p => p != page)) other.Visible = false;
        _current = page;
        _pageTitle.Text = def.Group + "  ›  " + def.Title;
        _clock.Text = _s.Clock.Now.ToString("dd.MM.yyyy HH:mm");
        page.Focus();
        return page;
    }

    public T Page<T>(string key) where T : PageBase => (T)ShowPage(key);

    internal void ShowHotkeys() => Dialogs.Info(this,
        "Ctrl+1 … Ctrl+7 — перехід між основними розділами\n" +
        "Insert — додати запис\nF2 або Enter — змінити вибраний запис\nDelete — видалити запис\n" +
        "F5 — оновити дані / виконати запит\nCtrl+F — перейти до полів пошуку\nCtrl+Q — показати SQL (у «Запитах та звітах»)\n" +
        "Esc — закрити вікно редагування без збереження", "Гарячі клавіші");

    private void ShowAbout() => Dialogs.Info(this,
        "Інформаційна система «Спортивний клуб».\nКурсова робота з дисципліни «Технології проектування та адміністрування баз даних та сховищ даних».\n" +
        "Виконав: Якименко О. О., група ТЦР-31.\nMS SQL Server 2022 Express, .NET 10, Entity Framework Core 10, Windows Forms.", "Про програму");
}
