using System.Data;
using System.Globalization;
using System.Text;
using SportClub.Core;
using SportClub.Core.Reports;
using SportClub.Core.Services;
using SportClub.Data.Entities;
using SportClub.WinForms.Forms;
using SportClub.WinForms.Ui;

namespace SportClub.WinForms.Pages;

/// <summary>Вкладка «Запити та звіти»: вибір запиту, параметри, результат, текст SQL і експорт у CSV.</summary>
public sealed class ReportsPage : PageBase
{
    private readonly ListBox _list;
    private readonly Label _title, _description, _summary;
    private readonly FlowLayoutPanel _params;
    private readonly DataGridView _grid;
    private readonly Dictionary<string, Func<object?>> _values = new();
    private IReadOnlyList<ReportInfo> _catalog = [];
    private ReportResult? _result;

    public ReportsPage(SportClubServices s) : base(s, "Запити та звіти")
    {
        var header = new Label { Text = "Запити та звіти", Font = Theme.Title, ForeColor = Theme.Primary, AutoSize = true, Dock = DockStyle.Top, Padding = new Padding(0, 0, 0, 6) };

        _list = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false, BorderStyle = BorderStyle.None, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 34, Font = Theme.Base };
        _list.DrawItem += DrawReportItem;
        _list.SelectedIndexChanged += (_, _) => ShowParams();
        var listHost = new Panel { Dock = DockStyle.Left, Width = 260, Padding = new Padding(1), BackColor = Color.FromArgb(210, 218, 228) };
        listHost.Controls.Add(_list);

        _title = new Label { Dock = DockStyle.Top, AutoSize = true, Font = Theme.Subtitle, ForeColor = Theme.Primary };
        _description = new Label { Dock = DockStyle.Top, AutoSize = true, ForeColor = Theme.Muted, Padding = new Padding(0, 2, 0, 6) };
        _params = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true };

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(0, 4, 0, 6) };
        buttons.Controls.Add(Theme.Button("▶ Виконати (F5)", (_, _) => Execute(), primary: true, width: 150));
        buttons.Controls.Add(Theme.Button("Показати SQL", (_, _) => ShowSql(), width: 130));
        buttons.Controls.Add(Theme.Button("Експорт у CSV", (_, _) => ExportCsv(), width: 130));

        _grid = new DataGridView { Dock = DockStyle.Fill };
        Theme.StyleGrid(_grid);
        _grid.DataBindingComplete += (_, _) => FormatResult();
        var gridHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(1), BackColor = Color.FromArgb(210, 218, 228) };
        gridHost.Controls.Add(_grid);
        _summary = new Label { Dock = DockStyle.Bottom, Height = 26, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Theme.Muted };

        var right = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14, 0, 0, 0) };
        right.Controls.Add(gridHost);
        right.Controls.Add(_summary);
        right.Controls.Add(buttons);
        right.Controls.Add(_params);
        right.Controls.Add(_description);
        right.Controls.Add(_title);

        Controls.Add(right);
        Controls.Add(listHost);
        Controls.Add(header);
    }

    public IReadOnlyList<ReportInfo> Catalog => _catalog;
    public ReportResult? Result => _result;

    public override void RefreshData()
    {
        if (_catalog.Count > 0) return;
        _catalog = S.Reports.Catalog();
        _list.DataSource = _catalog.ToList();
        _list.DisplayMember = nameof(ReportInfo.Title);
    }

    public void Select(string key)
    {
        RefreshData();
        _list.SelectedIndex = _catalog.ToList().FindIndex(r => r.Key == key);
    }

    private ReportInfo? Current => _list.SelectedItem as ReportInfo;

    private void DrawReportItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        var selected = (e.State & DrawItemState.Selected) != 0;
        using var back = new SolidBrush(selected ? Theme.Accent : e.Index % 2 == 0 ? Color.White : Theme.AltRow);
        e.Graphics.FillRectangle(back, e.Bounds);
        var text = ((ReportInfo)_list.Items[e.Index]).Title;
        TextRenderer.DrawText(e.Graphics, text, Theme.Base, Rectangle.Inflate(e.Bounds, -8, 0), selected ? Color.White : Color.Black,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
    }

    // ------------------------------------------------------------ параметри
    private void ShowParams()
    {
        if (Current is not { } r) return;
        _title.Text = r.Title;
        _description.Text = r.Description;
        _description.MaximumSize = new Size(Math.Max(400, _params.Width - 20), 0);
        _params.SuspendLayout();
        _params.Controls.Clear();
        _values.Clear();
        foreach (var p in r.Params) AddParam(p);
        _params.ResumeLayout();
        _grid.DataSource = null;
        _summary.Text = "Натисніть «Виконати» (F5).";
        _result = null;
    }

    private void AddParam(ReportParam p)
    {
        Control control;
        switch (p.Kind)
        {
            case ParamKind.Date:
                var d = new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy", Width = 130, Value = ((DateOnly)p.Default!).ToDateTime(TimeOnly.MinValue) };
                _values[p.Name] = () => DateOnly.FromDateTime(d.Value);
                control = d; break;
            case ParamKind.Integer:
            case ParamKind.Decimal:
                var n = new NumericUpDown { Width = 110, Minimum = p.Min, Maximum = p.Max, DecimalPlaces = p.Kind == ParamKind.Decimal ? 2 : 0, ThousandsSeparator = true, Value = Convert.ToDecimal(p.Default ?? p.Min) };
                _values[p.Name] = p.Kind == ParamKind.Integer ? () => (int)n.Value : () => n.Value;
                control = n; break;
            case ParamKind.Bool:
                var c = new CheckBox { Text = p.Label, AutoSize = true, Checked = p.Default is true, Margin = new Padding(0, 4, 0, 0) };
                _values[p.Name] = () => c.Checked;
                control = c; break;
            default:
                var items = p.Kind switch
                {
                    ParamKind.Trainer => S.Trainers.Lookup().Select(x => new KeyValuePair<object?, string>(x.Id, x.Text)),
                    ParamKind.Hall => S.Halls.Lookup().Select(x => new KeyValuePair<object?, string>(x.Id, x.Text)),
                    ParamKind.Activity => S.Activities.Lookup().Select(x => new KeyValuePair<object?, string>(x.Id, x.Text)),
                    ParamKind.Level => Labels.Options<ActivityLevel>(l => l.Ua()).Select(x => new KeyValuePair<object?, string>(x.Key, x.Value)),
                    _ => Labels.Options<PaymentMethod>(m => m.Ua()).Select(x => new KeyValuePair<object?, string>(x.Key, x.Value)),
                };
                var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200, DropDownWidth = 280 };
                cb.DataSource = new[] { new KeyValuePair<object?, string>(null, "(усі)") }.Concat(items).ToList();
                cb.DisplayMember = "Value"; cb.ValueMember = "Key";
                _values[p.Name] = () => cb.SelectedItem is KeyValuePair<object?, string> kv ? kv.Key : null;
                control = cb; break;
        }

        var box = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 14, 4) };
        box.Controls.Add(new Label { Text = p.Kind == ParamKind.Bool ? " " : p.Label, AutoSize = true, Font = Theme.Small, ForeColor = Theme.Muted, Margin = new Padding(0, 2, 0, 1) });
        control.Margin = new Padding(0);
        box.Controls.Add(control);
        _params.Controls.Add(box);
    }

    // ------------------------------------------------------------ виконання
    public void Execute()
    {
        if (Current is not { } r) return;
        Safe(() =>
        {
            var values = _values.ToDictionary(kv => kv.Key, kv => kv.Value());
            _result = S.Reports.Run(r.Key, values);
            _grid.DataSource = _result.Table;
            var rows = _result.Table.Rows.Count - (HasTotal(_result.Table) ? 1 : 0);
            _summary.Text = $"Рядків: {rows}" + (_result.Summary is { } s ? $"   •   {s}" : "");
            SetStatus($"{r.Title}: {_summary.Text}");
        });
    }

    private static bool HasTotal(DataTable t) => t.Rows.Count > 0 && t.Rows[^1][0] is string s && s == "УСЬОГО";

    private void FormatResult()
    {
        Theme.FormatColumns(_grid);
        foreach (DataGridViewColumn c in _grid.Columns)
        {
            c.SortMode = DataGridViewColumnSortMode.NotSortable;
            if (c.ValueType == typeof(DateOnly)) c.DefaultCellStyle.Format = "dd.MM.yyyy";
            if (c.ValueType == typeof(DateTime)) c.DefaultCellStyle.Format = "dd.MM.yyyy HH:mm";
        }
        if (_result is { } r && HasTotal(r.Table))
        {
            var last = _grid.Rows[^1];
            last.DefaultCellStyle.Font = Theme.Bold;
            last.DefaultCellStyle.BackColor = Theme.HeaderBack;
        }
        _grid.ClearSelection();
    }

    public SqlViewForm? CreateSqlForm() => _result is null ? null : new SqlViewForm(_result.Title, _result.Sql);

    private void ShowSql()
    {
        if (_result is null) { Execute(); if (_result is null) return; }
        using var f = CreateSqlForm()!;
        f.ShowDialog(FindForm());
    }

    private void ExportCsv()
    {
        if (_result is null) { Dialogs.Info(FindForm(), "Спочатку виконайте запит."); return; }
        using var dlg = new SaveFileDialog { Filter = "CSV (роздільник ;)|*.csv", FileName = $"{Current?.Key}_{S.Clock.Today:yyyyMMdd}.csv" };
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK) return;
        File.WriteAllText(dlg.FileName, ToCsv(_result.Table), new UTF8Encoding(true));
        SetStatus($"Експортовано: {dlg.FileName}");
    }

    public static string ToCsv(DataTable t)
    {
        static string Q(object? v)
        {
            var s = v switch
            {
                null or DBNull => "",
                DateOnly d => d.ToString("dd.MM.yyyy"),
                DateTime dt => dt.ToString("dd.MM.yyyy HH:mm"),
                IFormattable f => f.ToString(null, CultureInfo.GetCultureInfo("uk-UA")),
                _ => v.ToString() ?? "",
            };
            return s.Contains(';') || s.Contains('"') || s.Contains('\n') ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
        }
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(";", t.Columns.Cast<DataColumn>().Select(c => Q(c.ColumnName))));
        foreach (DataRow r in t.Rows) sb.AppendLine(string.Join(";", r.ItemArray.Select(Q)));
        return sb.ToString();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.F5) { Execute(); return true; }
        if (keyData == (Keys.Control | Keys.Q)) { ShowSql(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }
}
