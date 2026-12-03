using System.Drawing.Drawing2D;

namespace Dormitory.UI.Controls;

/// <summary>Панель-картка із заокругленими кутами та необов'язковим заголовком.</summary>
public class CardPanel : Panel
{
    private string _title;
    public int Radius { get; set; } = 14;
    public Color FillColor { get; set; } = Theme.Surface;
    public string Glyph { get; set; }

    public string Title
    {
        get => _title;
        set
        {
            _title = value;
            Padding = new Padding(16, string.IsNullOrEmpty(value) ? 16 : 54, 16, 16);
            Invalidate();
        }
    }

    public CardPanel(string title = null)
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Surface;
        ForeColor = Theme.Text;
        Title = title;
    }

    protected override void OnPaintBackground(PaintEventArgs e) => e.Graphics.Clear(Parent?.BackColor ?? Theme.Background);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Hq(g);
        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = Theme.RoundRect(r, Radius);
        using (var b = new SolidBrush(FillColor)) g.FillPath(b, path);
        using (var p = new Pen(Theme.Alpha(Theme.Border, 160))) g.DrawPath(p, path);

        if (!string.IsNullOrEmpty(_title))
        {
            float x = 18;
            if (!string.IsNullOrEmpty(Glyph))
            {
                Theme.DrawCentered(g, Glyph, Theme.Icon(11f), Theme.Accent2, new RectangleF(16, 14, 22, 26));
                x = 44;
            }
            Theme.DrawLeft(g, _title, Theme.Semibold(11.5f), Theme.Text, new RectangleF(x, 14, Width - x - 16, 26));
        }
    }
}

/// <summary>Картка показника для головної панелі.</summary>
public class StatCard : Control
{
    private string _value = "0", _caption = "", _hint = "";
    public Color AccentColor { get; set; } = Theme.Accent;
    public string Glyph { get; set; } = Icons.Info;

    public string Value { get => _value; set { _value = value; Invalidate(); } }
    public string Caption { get => _caption; set { _caption = value; Invalidate(); } }
    public string Hint { get => _hint; set { _hint = value; Invalidate(); } }

    public StatCard(string caption, string glyph, Color accent)
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Caption = caption;
        Glyph = glyph;
        AccentColor = accent;
        Height = 128;
        Margin = new Padding(0);
    }

    protected override void OnPaintBackground(PaintEventArgs e) => e.Graphics.Clear(Parent?.BackColor ?? Theme.Background);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Hq(g);
        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = Theme.RoundRect(r, 16);
        using (var b = new LinearGradientBrush(r, Theme.Surface, Theme.Blend(Theme.Surface, AccentColor, 0.12f), LinearGradientMode.ForwardDiagonal))
            g.FillPath(b, path);
        using (var p = new Pen(Theme.Alpha(AccentColor, 70))) g.DrawPath(p, path);

        // декоративні кола
        var state = g.Save();
        g.SetClip(path);
        using (var c = new SolidBrush(Theme.Alpha(AccentColor, 18)))
        {
            g.FillEllipse(c, Width - 90, -40, 140, 140);
            g.FillEllipse(c, Width - 50, Height - 50, 90, 90);
        }
        g.Restore(state);

        // іконка
        var ir = new RectangleF(Width - 64, 20, 44, 44);
        using (var ip = Theme.RoundRect(ir, 12))
        using (var ib = new SolidBrush(Theme.Alpha(AccentColor, 45)))
            g.FillPath(ib, ip);
        Theme.DrawCentered(g, Glyph, Theme.Icon(15f), AccentColor, ir);

        Theme.DrawLeft(g, _caption, Theme.Font(9.5f), Theme.TextMuted, new RectangleF(20, 18, Width - 92, 24));
        float size = 22f;
        while (size > 12f && g.MeasureString(_value, Theme.Font(size, FontStyle.Bold)).Width > Width - 84) size -= 1f;
        Theme.DrawLeft(g, _value, Theme.Font(size, FontStyle.Bold), Theme.Text, new RectangleF(18, 42, Width - 76, 46));
        Theme.DrawLeft(g, _hint, Theme.Font(9f), Theme.Blend(AccentColor, Color.White, 0.25f), new RectangleF(20, 92, Width - 30, 22));
    }
}

/// <summary>Стовпчикова діаграма (малюється вручну через GDI+).</summary>
public class BarChart : Control
{
    public record Bar(string Label, double Value, double Max, string Caption);
    private List<Bar> _bars = new();
    private int _hover = -1;

    public BarChart()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Surface;
    }

    public void SetData(IEnumerable<Bar> bars)
    {
        _bars = bars.ToList();
        Invalidate();
    }

    private RectangleF BarRect(int i, RectangleF area, double max)
    {
        float slot = area.Width / Math.Max(1, _bars.Count);
        float bw = Math.Min(54, slot * 0.55f);
        float h = max <= 0 ? 0 : (float)(_bars[i].Value / max * area.Height);
        return new RectangleF(area.X + slot * i + (slot - bw) / 2, area.Bottom - h, bw, h);
    }

    private RectangleF Area => new(40, 24, Width - 56, Height - 64);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        int h = -1;
        float slot = Area.Width / Math.Max(1, _bars.Count);
        if (e.X > Area.X && e.X < Area.Right) h = (int)((e.X - Area.X) / slot);
        if (h >= _bars.Count) h = -1;
        if (h != _hover) { _hover = h; Invalidate(); }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e) { _hover = -1; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        Theme.Hq(g);
        if (_bars.Count == 0)
        {
            Theme.DrawCentered(g, "Немає даних", Theme.Font(10f), Theme.TextMuted, ClientRectangle);
            return;
        }
        var area = Area;
        double max = Math.Max(1, _bars.Max(b => b.Max));

        // сітка
        using var gridPen = new Pen(Theme.Alpha(Theme.Border, 120)) { DashStyle = DashStyle.Dash };
        for (int i = 0; i <= 4; i++)
        {
            float y = area.Bottom - area.Height * i / 4f;
            g.DrawLine(gridPen, area.X, y, area.Right, y);
            Theme.DrawLeft(g, Math.Round(max * i / 4).ToString(), Theme.Font(8f), Theme.TextMuted, new RectangleF(0, y - 10, 36, 20));
        }

        for (int i = 0; i < _bars.Count; i++)
        {
            var bar = _bars[i];
            var full = BarRect(i, area, max);
            var capRect = new RectangleF(full.X, area.Bottom - (float)(bar.Max / max * area.Height), full.Width, (float)(bar.Max / max * area.Height));
            using (var cp = Theme.RoundRect(capRect, 8))
            using (var cb = new SolidBrush(Theme.Alpha(Theme.SurfaceAlt, 200)))
                g.FillPath(cb, cp);

            if (full.Height > 1)
            {
                using var bp = Theme.RoundRect(full, 8);
                using var bb = new LinearGradientBrush(new RectangleF(full.X, full.Y - 1, full.Width, full.Height + 2),
                    Theme.Blend(Theme.Accent2, Color.White, i == _hover ? 0.25f : 0f), Theme.Accent, LinearGradientMode.Vertical);
                g.FillPath(bb, bp);
            }
            float slot = area.Width / _bars.Count;
            Theme.DrawCentered(g, bar.Label, Theme.Font(9f), i == _hover ? Theme.Text : Theme.TextMuted,
                new RectangleF(area.X + slot * i, area.Bottom + 6, slot, 20));
            Theme.DrawCentered(g, bar.Caption, Theme.Font(8f), Theme.TextMuted,
                new RectangleF(area.X + slot * i, area.Bottom + 24, slot, 18));

            if (i == _hover)
            {
                string tip = $"{bar.Value:0} / {bar.Max:0}";
                var ts = g.MeasureString(tip, Theme.Semibold(9f));
                var tr = new RectangleF(full.X + full.Width / 2 - ts.Width / 2 - 8, capRect.Y - 30, ts.Width + 16, 24);
                using var tp = Theme.RoundRect(tr, 6);
                using var tb = new SolidBrush(Theme.SurfaceHover);
                g.FillPath(tb, tp);
                Theme.DrawCentered(g, tip, Theme.Semibold(9f), Color.White, tr);
            }
        }
    }
}

/// <summary>Кільцева діаграма заповненості.</summary>
public class DonutChart : Control
{
    private double _value;
    private double _shown;
    private readonly System.Windows.Forms.Timer _anim = new() { Interval = 15 };
    public string Caption { get; set; } = "";
    public string Legend1 { get; set; } = "";
    public string Legend2 { get; set; } = "";

    public double Value
    {
        get => _value;
        set { _value = Math.Clamp(value, 0, 1); _shown = 0; _anim.Start(); }
    }

    public DonutChart()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Surface;
        _anim.Tick += (_, _) =>
        {
            _shown += (_value - _shown) * 0.12;
            if (Math.Abs(_value - _shown) < 0.002) { _shown = _value; _anim.Stop(); }
            Invalidate();
        };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        Theme.Hq(g);
        float size = Math.Min(Width, Height - 60) - 20;
        if (size < 40) return;
        var r = new RectangleF((Width - size) / 2, 6, size, size);
        float thick = Math.Max(14, size * 0.12f);
        var inner = RectangleF.Inflate(r, -thick / 2, -thick / 2);

        using (var bgPen = new Pen(Theme.SurfaceAlt, thick)) g.DrawEllipse(bgPen, inner);
        if (_shown > 0.001)
        {
            using var brush = new LinearGradientBrush(r, Theme.Accent, Theme.Accent2, LinearGradientMode.ForwardDiagonal);
            using var pen = new Pen(brush, thick) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawArc(pen, inner, -90, (float)(360 * _shown));
        }
        var pctFont = Theme.Font(Math.Max(10f, size / 8f), FontStyle.Bold);
        float pctH = g.MeasureString("100%", pctFont).Height;
        float capH = g.MeasureString("Ag", Theme.Font(8.5f)).Height;
        float top = r.Y + (r.Height - pctH - capH) / 2;
        Theme.DrawCentered(g, $"{_shown * 100:0}%", pctFont, Theme.Text, new RectangleF(r.X, top, r.Width, pctH));
        if (inner.Width - thick > g.MeasureString(Caption, Theme.Font(8.5f)).Width)
            Theme.DrawCentered(g, Caption, Theme.Font(8.5f), Theme.TextMuted, new RectangleF(r.X, top + pctH - 2, r.Width, capH));

        float ly = r.Bottom + 14;
        DrawLegend(g, Theme.Accent, Legend1, new RectangleF(10, ly, Width - 20, 20));
        DrawLegend(g, Theme.SurfaceHover, Legend2, new RectangleF(10, ly + 22, Width - 20, 20));
    }

    private static void DrawLegend(Graphics g, Color c, string text, RectangleF r)
    {
        var size = g.MeasureString(text, Theme.Font(9f));
        float x = r.X + (r.Width - size.Width - 18) / 2;
        using (var b = new SolidBrush(c)) g.FillEllipse(b, x, r.Y + 5, 10, 10);
        Theme.DrawLeft(g, text, Theme.Font(9f), Theme.TextMuted, new RectangleF(x + 16, r.Y, size.Width + 6, r.Height));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _anim.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Список з власним малюванням (події, боржники тощо).</summary>
public class FancyList : ListBox
{
    public record Item(string Glyph, Color Color, string Title, string Subtitle, string Right = null);

    public FancyList()
    {
        DrawMode = DrawMode.OwnerDrawFixed;
        ItemHeight = 54;
        BorderStyle = BorderStyle.None;
        BackColor = Theme.Surface;
        ForeColor = Theme.Text;
        IntegralHeight = false;
        SelectionMode = SelectionMode.None;
    }

    public void SetItems(IEnumerable<Item> items)
    {
        BeginUpdate();
        Items.Clear();
        foreach (var i in items) Items.Add(i);
        EndUpdate();
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        var g = e.Graphics;
        using (var bg = new SolidBrush(BackColor)) g.FillRectangle(bg, e.Bounds);
        if (e.Index < 0 || e.Index >= Items.Count) return;
        Theme.Hq(g);
        var it = (Item)Items[e.Index];
        var b = e.Bounds;
        var ir = new RectangleF(b.X + 4, b.Y + 9, 36, 36);
        using (var ip = Theme.RoundRect(ir, 10))
        using (var ib = new SolidBrush(Theme.Alpha(it.Color, 40)))
            g.FillPath(ib, ip);
        Theme.DrawCentered(g, it.Glyph, Theme.Icon(11f), it.Color, ir);

        float rightW = 0;
        if (!string.IsNullOrEmpty(it.Right))
        {
            rightW = g.MeasureString(it.Right, Theme.Semibold(10f)).Width + 8;
            Theme.DrawLeft(g, it.Right, Theme.Semibold(10f), it.Color, new RectangleF(b.Right - rightW - 4, b.Y, rightW + 4, b.Height));
        }
        Theme.DrawLeft(g, it.Title, Theme.Font(10f), Theme.Text, new RectangleF(b.X + 52, b.Y + 7, b.Width - 60 - rightW, 22));
        Theme.DrawLeft(g, it.Subtitle, Theme.Font(8.5f), Theme.TextMuted, new RectangleF(b.X + 52, b.Y + 27, b.Width - 60 - rightW, 20));
        if (e.Index < Items.Count - 1)
            using (var p = new Pen(Theme.Alpha(Theme.Border, 90)))
                g.DrawLine(p, b.X + 52, b.Bottom - 1, b.Right - 4, b.Bottom - 1);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
    }
}
