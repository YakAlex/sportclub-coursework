using SportClub.Core;
using SportClub.WinForms.Ui;

namespace SportClub.WinForms.Forms;

/// <summary>
/// Базова форма додавання / редагування запису.
/// Рівень 1 валідації (UI): ValidateUi перевіряє обов'язкові поля й формати ще до звернення до сервісу.
/// Рівні 2–3 (сервіс і БД) повертають ValidationException (помилки біля полів) або BusinessRuleException (вікно повідомлення).
/// Помилка показується значком ErrorProvider, підсвіченням поля і червоним текстом під полем.
/// </summary>
public abstract class EditForm : Form
{
    private readonly TableLayoutPanel _fields;
    private readonly ErrorProvider _errors;
    private readonly Label _summary;
    private readonly Label _info;
    private readonly Dictionary<string, (Control Control, Label Error)> _map = new();

    protected EditForm(string title, string? subtitle = null)
    {
        Text = title;
        Font = Theme.Base;
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = MaximizeBox = false;
        ShowInTaskbar = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        KeyPreview = true;
        Padding = new Padding(18, 12, 18, 12);
        _errors = new ErrorProvider(this) { BlinkStyle = ErrorBlinkStyle.NeverBlink };

        var root = new TableLayoutPanel { ColumnCount = 1, AutoSize = true, Dock = DockStyle.Fill };
        root.Controls.Add(new Label { Text = title, Font = Theme.Subtitle, ForeColor = Theme.Primary, AutoSize = true, Margin = new Padding(0, 0, 0, 2) });
        _info = new Label { Text = subtitle ?? "", AutoSize = true, ForeColor = Theme.Muted, MaximumSize = new Size(560, 0), Margin = new Padding(0, 0, 0, 10), Visible = subtitle is not null };
        root.Controls.Add(_info);

        _fields = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Margin = new Padding(0) };
        _fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        _fields.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        root.Controls.Add(_fields);

        _summary = new Label { AutoSize = true, ForeColor = Theme.ErrorText, MaximumSize = new Size(560, 0), Visible = false, Margin = new Padding(0, 8, 0, 0) };
        root.Controls.Add(_summary);

        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 12, 0, 0) };
        var cancel = Theme.Button("Скасувати", (_, _) => { DialogResult = DialogResult.Cancel; Close(); }, width: 110);
        var ok = Theme.Button("Зберегти", (_, _) => { if (TrySave()) { DialogResult = DialogResult.OK; Close(); } }, primary: true, width: 110);
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);
        root.Controls.Add(buttons);
        Controls.Add(root);
        AcceptButton = ok;
        CancelButton = cancel;
    }

    /// <summary>Підказка під заголовком форми (наприклад, залишок до сплати).</summary>
    protected string Info
    {
        get => _info.Text;
        set { _info.Text = value; _info.Visible = !string.IsNullOrEmpty(value); }
    }

    protected T Field<T>(string name, string label, T control, string? hint = null) where T : Control
    {
        var cell = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 0, 4) };
        if (control.Width < 100 || control is TextBox or ComboBox) control.Width = control is CheckBox ? control.Width : Math.Max(control.Width, 340);
        control.Margin = new Padding(0, 3, 26, 0);
        cell.Controls.Add(control);
        if (hint is not null) cell.Controls.Add(new Label { Text = hint, AutoSize = true, ForeColor = Theme.Muted, Font = Theme.Small, MaximumSize = new Size(Math.Max(control.Width, 340), 0), Margin = new Padding(0, 1, 0, 0) });
        var err = new Label { AutoSize = true, ForeColor = Theme.ErrorText, Font = Theme.Small, Visible = false, MaximumSize = new Size(360, 0), Margin = new Padding(0, 1, 0, 0) };
        cell.Controls.Add(err);
        var row = _fields.RowCount++;
        _fields.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new Padding(0, 7, 8, 0) }, 0, row);
        _fields.Controls.Add(cell, 1, row);
        _errors.SetIconAlignment(control, ErrorIconAlignment.MiddleRight);
        _errors.SetIconPadding(control, 4);
        _map[name] = (control, err);
        return control;
    }

    protected TextBox TextField(string name, string label, int maxLength, string? placeholder = null, string? hint = null) =>
        Field(name, label, new TextBox { MaxLength = maxLength + 20, PlaceholderText = placeholder ?? "" }, hint);

    protected TextBox MultilineField(string name, string label, int maxLength) =>
        Field(name, label, new TextBox { Multiline = true, Height = 64, MaxLength = maxLength + 50, ScrollBars = ScrollBars.Vertical });

    protected DateTimePicker DateField(string name, string label, string format = "dd.MM.yyyy") =>
        Field(name, label, new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = format, Width = 160 });

    protected NumericUpDown NumberField(string name, string label, decimal min, decimal max, int decimals = 0, string? hint = null) =>
        Field(name, label, new NumericUpDown { Minimum = min, Maximum = max, DecimalPlaces = decimals, ThousandsSeparator = true, Width = 160, TextAlign = HorizontalAlignment.Right }, hint);

    protected CheckBox CheckField(string name, string label, string text) =>
        Field(name, label, new CheckBox { Text = text, AutoSize = true });

    protected ComboBox ComboField(string name, string label, object items, string? hint = null)
    {
        var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 420, DropDownWidth = 560, MaxDropDownItems = 20 };
        c.DataSource = items;
        if (items is IEnumerable<LookupItem>) { c.DisplayMember = nameof(LookupItem.Text); c.ValueMember = nameof(LookupItem.Id); }
        else { c.DisplayMember = "Value"; c.ValueMember = "Key"; }
        return Field(name, label, c, hint);
    }

    protected static int SelectedId(ComboBox c) => c.SelectedItem is LookupItem li ? li.Id : 0;

    protected static void SelectId(ComboBox c, int id)
    {
        if (c.DataSource is IList<LookupItem> list && list.FirstOrDefault(x => x.Id == id) is { } item) c.SelectedItem = item;
    }

    protected static T SelectedEnum<T>(ComboBox c) where T : struct => c.SelectedValue is T v ? v : default;

    /// <summary>Заповнення полів значеннями (викликається під час завантаження форми).</summary>
    protected virtual void LoadValues() { }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        LoadValues();
    }

    /// <summary>Перевірка рівня UI (обов'язкові поля, формати). Помилки додаються в Check.</summary>
    protected virtual void ValidateUi(Check c) { }

    /// <summary>Формує сутність із полів і викликає сервіс (Create / Update).</summary>
    protected abstract void SaveEntity();

    /// <summary>Заповнює форму некоректними даними (для демонстрації валідації в режимі скріншотів).</summary>
    public virtual void FillDemoInvalid() { }

    public bool TrySave()
    {
        ClearErrors();
        var c = new Check();
        ValidateUi(c);
        if (c.HasErrors) { ShowErrors(c.Errors); return false; }
        try
        {
            UseWaitCursor = true;
            SaveEntity();
            return true;
        }
        catch (ValidationException ex) { ShowErrors(ex.Errors); return false; }
        catch (BusinessRuleException ex) { Dialogs.Error(this, ex.Message, "Неможливо зберегти"); return false; }
        finally { UseWaitCursor = false; }
    }

    private void ClearErrors()
    {
        foreach (var (control, err) in _map.Values)
        {
            _errors.SetError(control, "");
            err.Visible = false;
            if (control is TextBox or NumericUpDown) control.BackColor = SystemColors.Window;
        }
        _summary.Visible = false;
    }

    private void ShowErrors(IReadOnlyDictionary<string, string> errors)
    {
        var general = new List<string>();
        Control? first = null;
        foreach (var (field, message) in errors)
        {
            if (_map.TryGetValue(field, out var f))
            {
                _errors.SetError(f.Control, message);
                f.Error.Text = message;
                f.Error.Visible = true;
                if (f.Control is TextBox or NumericUpDown) f.Control.BackColor = Theme.ErrorBack;
                first ??= f.Control;
            }
            else general.Add(message);
        }
        _summary.Text = (errors.Count == 1 ? "Виправте помилку у формі." : $"Виправте помилки у формі ({errors.Count}).")
                        + (general.Count > 0 ? Environment.NewLine + string.Join(Environment.NewLine, general) : "");
        _summary.Visible = true;
        first?.Focus();
    }
}
