using System.ComponentModel;

namespace SportClub.WinForms.Ui;

/// <summary>Єдиний стиль інтерфейсу: кольори, шрифти, оформлення таблиць і кнопок.</summary>
public static class Theme
{
    public static readonly Color Primary = Color.FromArgb(31, 78, 121);
    public static readonly Color Accent = Color.FromArgb(46, 117, 182);
    public static readonly Color Background = Color.FromArgb(244, 246, 249);
    public static readonly Color Sidebar = Color.FromArgb(24, 52, 82);
    public static readonly Color SidebarHover = Color.FromArgb(38, 72, 108);
    public static readonly Color HeaderBack = Color.FromArgb(220, 230, 242);
    public static readonly Color AltRow = Color.FromArgb(247, 249, 252);
    public static readonly Color ErrorBack = Color.FromArgb(255, 235, 235);
    public static readonly Color ErrorText = Color.FromArgb(192, 0, 0);
    public static readonly Color Ok = Color.FromArgb(0, 128, 64);
    public static readonly Color Muted = Color.FromArgb(100, 110, 120);

    public static readonly Font Base = new("Segoe UI", 9.75f);
    public static readonly Font Bold = new("Segoe UI", 9.75f, FontStyle.Bold);
    public static readonly Font Small = new("Segoe UI", 8.5f);
    public static readonly Font Title = new("Segoe UI Semibold", 14f);
    public static readonly Font Subtitle = new("Segoe UI Semibold", 11f);
    public static readonly Font Mono = new("Consolas", 10f);

    public static void StyleGrid(DataGridView g)
    {
        g.BackgroundColor = Color.White;
        g.BorderStyle = BorderStyle.None;
        g.AllowUserToAddRows = false;
        g.AllowUserToDeleteRows = false;
        g.AllowUserToResizeRows = false;
        g.ReadOnly = true;
        g.MultiSelect = false;
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        g.RowHeadersVisible = false;
        g.AutoGenerateColumns = true;
        g.EnableHeadersVisualStyles = false;
        g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        g.GridColor = Color.FromArgb(225, 230, 236);
        g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        g.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = HeaderBack, ForeColor = Primary, Font = Bold, SelectionBackColor = HeaderBack,
            SelectionForeColor = Primary, Alignment = DataGridViewContentAlignment.MiddleLeft, Padding = new Padding(4, 0, 4, 0),
            WrapMode = DataGridViewTriState.True,
        };
        g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        g.DefaultCellStyle = new DataGridViewCellStyle
        {
            Font = Base, BackColor = Color.White, ForeColor = Color.FromArgb(30, 30, 30),
            SelectionBackColor = Color.FromArgb(204, 224, 245), SelectionForeColor = Color.Black, Padding = new Padding(3, 0, 3, 0),
        };
        g.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = AltRow };
        g.RowTemplate.Height = 26;
        typeof(DataGridView).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .SetValue(g, true);
    }

    /// <summary>Формати стовпців за типом даних і ширина за вмістом.</summary>
    public static void FormatColumns(DataGridView g, string? fillColumn = null)
    {
        foreach (DataGridViewColumn c in g.Columns)
        {
            var t = c.ValueType is { } vt ? Nullable.GetUnderlyingType(vt) ?? vt : typeof(string);
            if (t == typeof(DateOnly)) c.DefaultCellStyle.Format = "dd.MM.yyyy";
            else if (t == typeof(DateTime)) c.DefaultCellStyle.Format = "dd.MM.yyyy HH:mm";
            else if (t == typeof(decimal))
            {
                c.DefaultCellStyle.Format = "N2";
                c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
            else if (t == typeof(int)) c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            c.SortMode = DataGridViewColumnSortMode.Automatic;
            c.MinimumWidth = 40;
        }
        // Ширина за вмістом; довгий заголовок переноситься на два рядки (не ширше 90 пікселів).
        g.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.AllCellsExceptHeader);
        foreach (DataGridViewColumn c in g.Columns)
        {
            var header = c.GetPreferredWidth(DataGridViewAutoSizeColumnMode.ColumnHeader, true);
            var longestWord = c.HeaderText.Split(' ').Max(w => TextRenderer.MeasureText(w, Bold).Width) + 26;   // слово не переноситься
            var cap = Math.Max(90, longestWord);
            c.Width = Math.Min(360, Math.Max(c.Width, Math.Min(header, cap)));
        }
        var total = g.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).Sum(c => c.Width);
        var fill = (fillColumn is not null && g.Columns.Contains(fillColumn) ? g.Columns[fillColumn] : null)
                   ?? g.Columns.Cast<DataGridViewColumn>().LastOrDefault(c => c.Visible);
        var available = g.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 4;
        if (fill is not null && total < available)
        {
            fill.MinimumWidth = fill.Width;
            fill.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        }
        else if (total > available && available > 200)
        {
            var visible = g.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).ToList();
            int MinWidth(DataGridViewColumn c)
            {
                var t = c.ValueType is { } vt ? Nullable.GetUnderlyingType(vt) ?? vt : typeof(string);
                return t == typeof(string) && c.Width > 130 ? 110 : c.Width;
            }
            if (visible.Sum(MinWidth) > available)
            {
                // Широкі зведені таблиці: текстові стовпці лишаються, числові звужуються в однаковій пропорції.
                bool IsText(DataGridViewColumn c) => (c.ValueType is { } vt ? Nullable.GetUnderlyingType(vt) ?? vt : typeof(string)) == typeof(string);
                var textW = visible.Where(IsText).Sum(c => c.Width);
                var k = Math.Max(0.3, (double)(available - textW) / Math.Max(1, total - textW));
                foreach (var c in visible.Where(c => !IsText(c))) c.Width = Math.Max(40, (int)(c.Width * k));
                return;
            }
            // Не вміщується: числа й дати зберігають ширину, текстові стовпці стискаються пропорційно.
            foreach (var c in visible)
            {
                c.MinimumWidth = MinWidth(c);
                c.FillWeight = Math.Max(1, c.Width);
                c.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            }
        }
    }

    public static Button Button(string text, EventHandler onClick, bool primary = false, int width = 0)
    {
        var b = new Button
        {
            Text = text, AutoSize = width == 0, Width = width == 0 ? 75 : width, Height = 30, FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Accent : Color.White, ForeColor = primary ? Color.White : Primary, Font = Base,
            Cursor = Cursors.Hand, Padding = new Padding(8, 0, 8, 0), Margin = new Padding(3, 3, 6, 3),
            AutoSizeMode = AutoSizeMode.GrowOnly,
        };
        b.FlatAppearance.BorderColor = primary ? Accent : Color.FromArgb(180, 195, 215);
        b.Click += onClick;
        return b;
    }

    public static Label Label(string text, Font? font = null, Color? color = null) => new()
    {
        Text = text, AutoSize = true, Font = font ?? Base, ForeColor = color ?? Color.FromArgb(40, 40, 40), Margin = new Padding(3, 6, 3, 3),
    };
}

/// <summary>Список, що підтримує сортування стовпців у DataGridView (клік по заголовку).</summary>
public sealed class SortableBindingList<T> : BindingList<T>
{
    private bool _sorted;
    private ListSortDirection _direction;
    private PropertyDescriptor? _property;

    public SortableBindingList(IList<T> items) : base(new List<T>(items)) { }

    protected override bool SupportsSortingCore => true;
    protected override bool IsSortedCore => _sorted;
    protected override ListSortDirection SortDirectionCore => _direction;
    protected override PropertyDescriptor? SortPropertyCore => _property;

    protected override void ApplySortCore(PropertyDescriptor prop, ListSortDirection direction)
    {
        var list = (List<T>)Items;
        var cmp = Comparer<object?>.Create((a, b) => a is null ? (b is null ? 0 : -1) : b is null ? 1
            : a is IComparable ca ? ca.CompareTo(b) : string.CompareOrdinal(a.ToString(), b.ToString()));
        list.Sort((x, y) => direction == ListSortDirection.Ascending
            ? cmp.Compare(prop.GetValue(x), prop.GetValue(y))
            : cmp.Compare(prop.GetValue(y), prop.GetValue(x)));
        _property = prop; _direction = direction; _sorted = true;
        OnListChanged(new ListChangedEventArgs(ListChangedType.Reset, -1));
    }

    protected override void RemoveSortCore() { _sorted = false; _property = null; }
}
