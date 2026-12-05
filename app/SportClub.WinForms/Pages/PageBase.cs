using SportClub.Core;
using SportClub.Core.Services;
using SportClub.WinForms.Forms;
using SportClub.WinForms.Ui;

namespace SportClub.WinForms.Pages;

/// <summary>Сторінка головного вікна (вкладка в бічному меню).</summary>
public abstract class PageBase : UserControl
{
    protected PageBase(SportClubServices s, string title)
    {
        S = s;
        Title = title;
        Dock = DockStyle.Fill;
        BackColor = Theme.Background;
        Font = Theme.Base;
        Padding = new Padding(16, 10, 16, 10);
    }

    protected SportClubServices S { get; }
    public string Title { get; }

    /// <summary>Текст для рядка стану (кількість записів, підсумки).</summary>
    public event Action<string>? StatusChanged;
    protected void SetStatus(string text) => StatusChanged?.Invoke(text);

    public abstract void RefreshData();

    /// <summary>Безпечне виконання дії користувача: помилки показуються у вікні, застосунок не падає.</summary>
    protected void Safe(Action action)
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            action();
        }
        catch (Exception ex) when (ex is BusinessRuleException or ValidationException)
        {
            Dialogs.Error(FindForm(), ex.Message);
        }
        finally { Cursor = Cursors.Default; }
    }
}

/// <summary>
/// Загальна сторінка CRUD: панель розширеного пошуку, панель дій і таблиця.
/// Гарячі клавіші: Insert — додати, F2 / Enter — змінити, Delete — видалити, F5 — оновити, Ctrl+F — пошук.
/// </summary>
public abstract class EntityPage<TRow> : PageBase where TRow : class
{
    private readonly FlowLayoutPanel _filters;
    private readonly List<Action> _resets = [];
    private readonly ToolStrip _tools;
    private readonly Label _summary;
    private Control? _firstFilter;
    private List<TRow> _rows = [];

    protected readonly DataGridView Grid;

    protected EntityPage(SportClubServices s, string title, string entityGenitive) : base(s, title)
    {
        EntityGenitive = entityGenitive;
        Grid = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleGrid(Grid);
        Grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) EditSelected(); };
        Grid.DataBindingComplete += (_, _) =>
        {
            foreach (var name in HiddenColumns) if (Grid.Columns[name] is { } col) col.Visible = false;
            Theme.FormatColumns(Grid, FillColumn);
            FormatRows();
        };
        Grid.ColumnHeaderMouseClick += (_, _) => FormatRows();

        var header = new Label { Text = title, Font = Theme.Title, ForeColor = Theme.Primary, AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(0, 0, 0, 6) };

        var filterBox = new GroupBox { Text = "Розширений пошук", Dock = DockStyle.Top, Height = 80, Padding = new Padding(8, 4, 8, 6), ForeColor = Theme.Primary };
        _filters = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, ForeColor = Color.Black };
        filterBox.Controls.Add(_filters);
        // Висота панелі пошуку з урахуванням перенесення полів на новий рядок.
        void FitFilters()
        {
            var width = filterBox.ClientSize.Width - filterBox.Padding.Horizontal;
            if (width <= 0) return;
            var height = _filters.GetPreferredSize(new Size(width, 0)).Height;
            filterBox.Height = height + filterBox.Padding.Vertical + filterBox.DisplayRectangle.Top;
        }
        filterBox.Resize += (_, _) => FitFilters();
        _filters.ControlAdded += (_, _) => FitFilters();

        _tools = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden, Dock = DockStyle.Top, BackColor = Theme.Background, Padding = new Padding(0, 6, 0, 4), RenderMode = ToolStripRenderMode.System, ImageScalingSize = new Size(16, 16) };
        AddTool("＋ Додати", "Insert", (_, _) => AddNew());
        AddTool("✎ Змінити", "F2", (_, _) => EditSelected());
        AddTool("✕ Видалити", "Delete", (_, _) => DeleteSelected());
        _tools.Items.Add(new ToolStripSeparator());
        AddTool("⟳ Оновити", "F5", (_, _) => RefreshData());

        _summary = new Label { Dock = DockStyle.Bottom, AutoSize = false, Height = 26, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Theme.Muted };

        var gridHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(1), BackColor = Color.FromArgb(210, 218, 228) };
        gridHost.Controls.Add(Grid);
        Controls.Add(gridHost);
        Controls.Add(_summary);
        Controls.Add(_tools);
        Controls.Add(filterBox);
        Controls.Add(header);
    }

    protected string EntityGenitive { get; }
    protected virtual string? FillColumn => null;
    /// <summary>Стовпці, які не показуються в таблиці (дані залишаються доступними для пошуку).</summary>
    protected virtual string[] HiddenColumns => [];
    protected IReadOnlyList<TRow> Rows => _rows;

    // ------------------------------------------------------------ для нащадків
    protected abstract List<TRow> LoadRows();
    protected abstract int RowId(TRow row);
    public abstract EditForm CreateForm(int? id);
    protected abstract void DeleteEntity(int id);
    protected virtual string DeleteQuestion(TRow row) => $"Видалити {EntityGenitive} №{RowId(row)}?";
    protected virtual string? Summary(IReadOnlyList<TRow> rows) => null;
    protected virtual void StyleRow(DataGridViewRow gridRow, TRow row) { }

    /// <summary>Демонстраційні параметри пошуку (режим скріншотів).</summary>
    public virtual void ApplyDemoSearch() { }

    protected ToolStripButton AddTool(string text, string? shortcut, EventHandler onClick)
    {
        var b = new ToolStripButton(text) { ToolTipText = shortcut is null ? text : $"{text.TrimStart('＋', '✎', '✕', '⟳', ' ')} ({shortcut})", Margin = new Padding(0, 0, 6, 0), Padding = new Padding(6, 2, 6, 2) };
        b.Click += onClick;
        _tools.Items.Add(b);
        return b;
    }

    protected void AddToolSeparator() => _tools.Items.Add(new ToolStripSeparator());

    // ------------------------------------------------------------ фільтри
    private T AddFilter<T>(string label, T control, Action reset) where T : Control
    {
        var box = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 14, 0) };
        box.Controls.Add(new Label { Text = label, AutoSize = true, Font = Theme.Small, ForeColor = Theme.Muted, Margin = new Padding(0, 2, 0, 1) });
        control.Margin = new Padding(0);
        box.Controls.Add(control);
        _filters.Controls.Add(box);
        _resets.Add(reset);
        _firstFilter ??= control;
        if (control is TextBox tb) tb.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; RefreshData(); } };
        return control;
    }

    protected TextBox FilterText(string label, int width = 180, string? placeholder = null)
    {
        var t = new TextBox { Width = width, PlaceholderText = placeholder ?? "" };
        return AddFilter(label, t, () => t.Text = "");
    }

    /// <summary>Випадний список з першим елементом «(усі)» (значення null).</summary>
    protected ComboBox FilterCombo<T>(string label, IEnumerable<KeyValuePair<T?, string>> items, int width = 180)
    {
        var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = width, DropDownWidth = Math.Max(width, 260) };
        c.DataSource = new[] { new KeyValuePair<T?, string>(default, "(усі)") }.Concat(items).ToList();
        c.DisplayMember = "Value"; c.ValueMember = "Key";
        c.SelectedIndexChanged += (_, _) => { if (c.Focused) RefreshData(); };
        return AddFilter(label, c, () => c.SelectedIndex = 0);
    }

    protected ComboBox FilterLookup(string label, List<LookupItem> items, int width = 200) =>
        FilterCombo(label, items.Select(i => new KeyValuePair<int?, string>(i.Id, i.Text)), width);

    protected static T? ComboValue<T>(ComboBox c) where T : struct => c.SelectedValue is T v ? v : null;

    protected DateTimePicker FilterDate(string label, DateOnly? initial)
    {
        var d = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy", Width = 130, ShowCheckBox = true };
        void Reset()
        {
            d.Value = (initial ?? S.Clock.Today).ToDateTime(TimeOnly.MinValue);
            d.Checked = initial is not null;
        }
        Reset();
        return AddFilter(label, d, Reset);
    }

    protected static DateOnly? DateValue(DateTimePicker d) => d.Checked ? DateOnly.FromDateTime(d.Value) : null;

    protected NumericUpDown FilterNumber(string label, int max, int width = 70)
    {
        var n = new NumericUpDown { Width = width, Minimum = 0, Maximum = max };
        return AddFilter(label, n, () => n.Value = 0);
    }

    protected static int? NumberValue(NumericUpDown n) => n.Value > 0 ? (int)n.Value : null;

    protected CheckBox FilterCheck(string text, bool initial = false)
    {
        var c = new CheckBox { Text = text, AutoSize = true, Checked = initial, Margin = new Padding(0, 3, 0, 0) };
        c.CheckedChanged += (_, _) => { if (c.Focused) RefreshData(); };
        return AddFilter(" ", c, () => c.Checked = initial);
    }

    /// <summary>Кнопки «Знайти» і «Скинути» додаються після полів пошуку.</summary>
    protected void FilterButtons()
    {
        var box = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 14, 0, 0) };
        box.Controls.Add(Theme.Button("🔍 Знайти", (_, _) => RefreshData(), primary: true));
        box.Controls.Add(Theme.Button("Скинути", (_, _) => { foreach (var r in _resets) r(); RefreshData(); }));
        _filters.Controls.Add(box);
    }

    // ------------------------------------------------------------ дані та дії
    public override void RefreshData()
    {
        var selected = SelectedId();
        try
        {
            Cursor = Cursors.WaitCursor;
            _rows = LoadRows();
            Grid.DataSource = new SortableBindingList<TRow>(_rows);
            if (selected is { } id) SelectRow(id);
            var text = $"Знайдено записів: {_rows.Count}" + (Summary(_rows) is { } s ? $"   •   {s}" : "");
            _summary.Text = text;
            SetStatus(text);
        }
        catch (Exception ex) when (ex is BusinessRuleException or ValidationException) { Dialogs.Error(FindForm(), ex.Message); }
        finally { Cursor = Cursors.Default; }
    }

    private void FormatRows()
    {
        foreach (DataGridViewRow r in Grid.Rows)
            if (r.DataBoundItem is TRow row) StyleRow(r, row);
    }

    public int? SelectedId() => Grid.CurrentRow?.DataBoundItem is TRow r ? RowId(r) : null;

    public void SelectRow(int id)
    {
        foreach (DataGridViewRow r in Grid.Rows)
            if (r.DataBoundItem is TRow row && RowId(row) == id)
            {
                Grid.CurrentCell = r.Cells.Cast<DataGridViewCell>().First(c => c.Visible);
                return;
            }
    }

    protected void AddNew()
    {
        Safe(() =>
        {
            using var f = CreateForm(null);
            if (f.ShowDialog(FindForm()) == DialogResult.OK) { RefreshData(); SetStatus($"Додано {EntityGenitive}."); }
        });
    }

    protected void EditSelected()
    {
        if (SelectedId() is not { } id) { Dialogs.Info(FindForm(), $"Оберіть {EntityGenitive} у таблиці."); return; }
        Safe(() =>
        {
            using var f = CreateForm(id);
            if (f.ShowDialog(FindForm()) == DialogResult.OK) { RefreshData(); SetStatus($"Зміни збережено ({EntityGenitive} №{id})."); }
        });
    }

    protected void DeleteSelected()
    {
        if (Grid.CurrentRow?.DataBoundItem is not TRow row) { Dialogs.Info(FindForm(), $"Оберіть {EntityGenitive} у таблиці."); return; }
        DeleteRow(row);
    }

    public void DeleteRow(TRow row)
    {
        if (!Dialogs.Confirm(FindForm(), DeleteQuestion(row) + Environment.NewLine + "Дію не можна скасувати.", "Підтвердження видалення")) return;
        try
        {
            DeleteEntity(RowId(row));
            RefreshData();
            SetStatus($"Запис №{RowId(row)} видалено.");
        }
        catch (Exception ex) when (ex is BusinessRuleException or ValidationException)
        {
            Dialogs.Error(FindForm(), ex.Message, "Видалення неможливе");
        }
    }

    public TRow? FindRow(Func<TRow, bool> predicate) => _rows.FirstOrDefault(predicate);

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        var inText = ActiveControlDeep() is TextBoxBase or NumericUpDown or DateTimePicker or ComboBox;
        switch (keyData)
        {
            case Keys.Insert: AddNew(); return true;
            case Keys.F2: EditSelected(); return true;
            case Keys.Enter when Grid.Focused: EditSelected(); return true;
            case Keys.Delete when !inText: DeleteSelected(); return true;
            case Keys.F5: RefreshData(); return true;
            case Keys.Control | Keys.F: _firstFilter?.Focus(); return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private Control? ActiveControlDeep()
    {
        Control? c = FindForm()?.ActiveControl;
        while (c is ContainerControl cc && cc.ActiveControl is not null) c = cc.ActiveControl;
        return c;
    }
}
