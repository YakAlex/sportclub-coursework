namespace SportClub.WinForms.Ui;

public enum DialogKind { Info, Warning, Error, Question }

/// <summary>
/// Власне вікно повідомлень (замість MessageBox): єдиний стиль, український текст кнопок
/// і можливість зробити знімок у режимі скріншотів.
/// </summary>
public sealed class MessageDialog : Form
{
    public MessageDialog(string title, string text, DialogKind kind)
    {
        Text = title;
        Font = Theme.Base;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = MaximizeBox = false;
        ShowInTaskbar = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Color.White;
        Padding = new Padding(16, 16, 16, 10);

        var icon = kind switch
        {
            DialogKind.Error => SystemIcons.Error,
            DialogKind.Warning => SystemIcons.Warning,
            DialogKind.Question => SystemIcons.Question,
            _ => SystemIcons.Information,
        };
        var layout = new TableLayoutPanel { ColumnCount = 2, RowCount = 2, AutoSize = true, Dock = DockStyle.Fill };
        layout.Controls.Add(new PictureBox { Image = icon.ToBitmap(), SizeMode = PictureBoxSizeMode.AutoSize, Margin = new Padding(0, 2, 14, 0) }, 0, 0);
        layout.Controls.Add(new Label { Text = text, AutoSize = true, MaximumSize = new Size(470, 0), Font = Theme.Base, Margin = new Padding(0, 6, 0, 14) }, 1, 0);

        var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0) };
        if (kind == DialogKind.Question)
        {
            var no = Theme.Button("Ні", (_, _) => { DialogResult = DialogResult.No; Close(); }, width: 90);
            var yes = Theme.Button("Так", (_, _) => { DialogResult = DialogResult.Yes; Close(); }, primary: true, width: 90);
            buttons.Controls.Add(no); buttons.Controls.Add(yes);
            AcceptButton = yes; CancelButton = no;
        }
        else
        {
            var ok = Theme.Button("OK", (_, _) => { DialogResult = DialogResult.OK; Close(); }, primary: true, width: 90);
            buttons.Controls.Add(ok);
            AcceptButton = ok; CancelButton = ok;
        }
        layout.Controls.Add(buttons, 0, 1);
        layout.SetColumnSpan(buttons, 2);
        Controls.Add(layout);
        MinimumSize = new Size(360, 0);
    }
}

public static class Dialogs
{
    /// <summary>Перехоплювач для режиму скріншотів: показати немодально, зробити знімок, повернути відповідь.</summary>
    public static Func<Form, DialogResult>? Interceptor { get; set; }

    public static DialogResult Show(IWin32Window? owner, string title, string text, DialogKind kind)
    {
        using var d = new MessageDialog(title, text, kind);
        if (Interceptor is { } hook)
        {
            if (owner is Form f) { d.StartPosition = FormStartPosition.Manual; d.Load += (_, _) => d.Location = Center(f, d); }
            d.Show(owner);
            var r = hook(d);
            d.Close();
            return r;
        }
        return owner is null ? d.ShowDialog() : d.ShowDialog(owner);
    }

    public static Point Center(Form parent, Form child) =>
        new(parent.Left + (parent.Width - child.Width) / 2, parent.Top + (parent.Height - child.Height) / 2);

    public static void Error(IWin32Window? owner, string text, string title = "Помилка") => Show(owner, title, text, DialogKind.Error);
    public static void Warning(IWin32Window? owner, string text, string title = "Увага") => Show(owner, title, text, DialogKind.Warning);
    public static void Info(IWin32Window? owner, string text, string title = "Інформація") => Show(owner, title, text, DialogKind.Info);
    public static bool Confirm(IWin32Window? owner, string text, string title = "Підтвердження") =>
        Show(owner, title, text, DialogKind.Question) == DialogResult.Yes;
}
