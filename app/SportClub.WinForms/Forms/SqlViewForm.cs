using SportClub.WinForms.Ui;

namespace SportClub.WinForms.Forms;

/// <summary>Вікно з текстом SQL, який EF Core згенерував для запиту (IQueryable.ToQueryString()).</summary>
public sealed class SqlViewForm : Form
{
    public SqlViewForm(string title, string sql)
    {
        Text = "SQL-запит — " + title;
        Font = Theme.Base;
        BackColor = Color.White;
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(980, 640);
        MinimizeBox = false;
        ShowInTaskbar = false;
        Padding = new Padding(12);

        var caption = new Label
        {
            Text = "Текст SQL, згенерований EF Core для поточних параметрів (параметри підставлено як DECLARE):",
            Dock = DockStyle.Top, AutoSize = true, ForeColor = Theme.Muted, Padding = new Padding(0, 0, 0, 6),
        };
        var box = new TextBox
        {
            Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, WordWrap = true,
            Font = Theme.Mono, BackColor = Color.FromArgb(250, 251, 253), Text = sql.Replace("\r\n", "\n").Replace("\n", Environment.NewLine),
        };
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Padding = new Padding(0, 8, 0, 0) };
        var close = Theme.Button("Закрити", (_, _) => Close(), width: 110);
        buttons.Controls.Add(close);
        buttons.Controls.Add(Theme.Button("Копіювати", (_, _) => Clipboard.SetText(box.Text), primary: true, width: 110));
        Controls.Add(box);
        Controls.Add(buttons);
        Controls.Add(caption);
        CancelButton = close;
        Shown += (_, _) => { box.SelectionStart = 0; box.SelectionLength = 0; };
    }
}
