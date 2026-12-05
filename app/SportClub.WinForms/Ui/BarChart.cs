using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace SportClub.WinForms.Ui;

/// <summary>Простий стовпчиковий графік (власне малювання, без сторонніх бібліотек).</summary>
public sealed class BarChart : Control
{
    private IReadOnlyList<(string Label, decimal Value)> _data = [];

    public BarChart()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = Color.White;
        Font = Theme.Small;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Title { get; set; } = "";
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string ValueFormat { get; set; } = "N0";
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color BarColor { get; set; } = Theme.Accent;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<(string Label, decimal Value)> Data
    {
        get => _data;
        set { _data = value; Invalidate(); }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);
        using var titleBrush = new SolidBrush(Theme.Primary);
        g.DrawString(Title, Theme.Bold, titleBrush, 8, 6);
        if (_data.Count == 0) return;

        var top = 34; var bottom = Height - 34; var left = 12; var right = Width - 12;
        var max = Math.Max(1, _data.Max(d => d.Value));
        var slot = (right - left) / (float)_data.Count;
        var barW = Math.Min(56, slot * 0.6f);
        using var bar = new SolidBrush(BarColor);
        using var text = new SolidBrush(Color.FromArgb(50, 50, 50));
        using var axis = new Pen(Color.FromArgb(200, 205, 215));
        g.DrawLine(axis, left, bottom, right, bottom);
        using var center = new StringFormat { Alignment = StringAlignment.Center };
        using var labelFormat = new StringFormat { Alignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter };
        for (var i = 0; i < _data.Count; i++)
        {
            var (label, value) = _data[i];
            var h = (float)(value / max) * (bottom - top - 16);
            var x = left + slot * i + (slot - barW) / 2;
            g.FillRectangle(bar, x, bottom - h, barW, h);
            g.DrawString(value.ToString(ValueFormat), Font, text, new RectangleF(x - 20, bottom - h - 16, barW + 40, 16), center);
            g.DrawString(label, Font, text, new RectangleF(left + slot * i, bottom + 4, slot, 18), labelFormat);
        }
    }
}
