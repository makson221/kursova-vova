using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Dormitory.UI.Controls;

public enum ButtonKind { Primary, Secondary, Danger, Success, Ghost }

/// <summary>Анімована кнопка із заокругленими кутами та градієнтом.</summary>
public class RoundedButton : Control, IButtonControl
{
    private readonly System.Windows.Forms.Timer _anim = new() { Interval = 15 };
    private float _hoverT;
    private bool _hover, _down;

    public ButtonKind Kind { get; set; } = ButtonKind.Primary;
    public string Glyph { get; set; }
    public int Radius { get; set; } = 10;
    [DefaultValue(DialogResult.None)]
    public DialogResult DialogResult { get; set; }

    public RoundedButton(string text = "", string glyph = null, ButtonKind kind = ButtonKind.Primary)
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        Text = text;
        Glyph = glyph;
        Kind = kind;
        BackColor = Color.Transparent;
        ForeColor = Color.White;
        Font = Theme.Semibold(10f);
        Cursor = Cursors.Hand;
        Size = new Size(140, 40);
        _anim.Tick += (_, _) =>
        {
            float target = _hover ? 1f : 0f;
            _hoverT += (target - _hoverT) * 0.25f;
            if (Math.Abs(target - _hoverT) < 0.02f) { _hoverT = target; _anim.Stop(); }
            Invalidate();
        };
    }

    /// <summary>Підганяє ширину під текст.</summary>
    public RoundedButton AutoWidth(int extra = 0)
    {
        var size = TextRenderer.MeasureText(Text ?? "", Font);
        Width = size.Width + (string.IsNullOrEmpty(Glyph) ? 36 : 62) + extra;
        return this;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; _anim.Start(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; _anim.Start(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

    protected override void OnClick(EventArgs e)
    {
        if (!Enabled) return;
        var form = FindForm();
        if (form != null && DialogResult != DialogResult.None) form.DialogResult = DialogResult;
        base.OnClick(e);
    }

    public void NotifyDefault(bool value) { }
    public void PerformClick() => OnClick(EventArgs.Empty);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Hq(g);
        float shrink = _down ? 1.5f : 0f;
        var r = new RectangleF(0.5f + shrink, 0.5f + shrink, Width - 1.5f - shrink * 2, Height - 1.5f - shrink * 2);
        using var path = Theme.RoundRect(r, Radius);

        Color fore = Color.White;
        switch (Kind)
        {
            case ButtonKind.Primary:
                using (var b = Theme.AccentBrush(r, _hoverT * 0.15f)) g.FillPath(b, path);
                if (_hoverT > 0.01f)
                {
                    using var glow = new Pen(Theme.Alpha(Theme.Accent2, (int)(120 * _hoverT)), 1.5f);
                    g.DrawPath(glow, path);
                }
                break;
            case ButtonKind.Danger:
            case ButtonKind.Success:
                var baseColor = Kind == ButtonKind.Danger ? Theme.Danger : Theme.Success;
                using (var b = new SolidBrush(Theme.Blend(Theme.Alpha(baseColor, 45), Theme.Alpha(baseColor, 90), _hoverT)))
                    g.FillPath(b, path);
                using (var p = new Pen(Theme.Alpha(baseColor, 160))) g.DrawPath(p, path);
                fore = Theme.Blend(baseColor, Color.White, 0.35f);
                break;
            case ButtonKind.Secondary:
                using (var b = new SolidBrush(Theme.Blend(Theme.SurfaceAlt, Theme.SurfaceHover, _hoverT))) g.FillPath(b, path);
                using (var p = new Pen(Theme.Blend(Theme.Border, Theme.Accent, _hoverT * 0.6f))) g.DrawPath(p, path);
                fore = Theme.Text;
                break;
            case ButtonKind.Ghost:
                if (_hoverT > 0.01f)
                    using (var b = new SolidBrush(Theme.Alpha(Theme.SurfaceHover, (int)(255 * _hoverT)))) g.FillPath(b, path);
                fore = Theme.Blend(Theme.TextMuted, Theme.Text, _hoverT);
                break;
        }

        if (!Enabled)
        {
            using var dim = new SolidBrush(Theme.Alpha(Theme.Background, 150));
            g.FillPath(dim, path);
        }

        // Іконка + текст по центру
        var textSize = string.IsNullOrEmpty(Text) ? SizeF.Empty : g.MeasureString(Text, Font);
        float glyphW = string.IsNullOrEmpty(Glyph) ? 0 : 18;
        float gap = glyphW > 0 && textSize.Width > 0 ? 8 : 0;
        float total = glyphW + gap + textSize.Width;
        float x = (Width - total) / 2f;
        if (glyphW > 0)
            Theme.DrawCentered(g, Glyph, Theme.Icon(10.5f), fore, new RectangleF(x, 0, glyphW, Height));
        if (textSize.Width > 0)
            Theme.DrawLeft(g, Text, Font, fore, new RectangleF(x + glyphW + gap, 0, textSize.Width + 4, Height));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _anim.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Пункт бічного меню з індикатором активності.</summary>
public class SidebarButton : Control
{
    private readonly System.Windows.Forms.Timer _anim = new() { Interval = 15 };
    private float _hoverT, _activeT;
    private bool _hover, _active;

    public string Glyph { get; set; }
    public string Badge { get; set; }

    public bool Active
    {
        get => _active;
        set { _active = value; _anim.Start(); }
    }

    public SidebarButton(string text, string glyph)
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Text = text;
        Glyph = glyph;
        BackColor = Theme.Sidebar;
        Font = Theme.Font(10.5f);
        Height = 46;
        Cursor = Cursors.Hand;
        _anim.Tick += (_, _) =>
        {
            _hoverT += ((_hover ? 1f : 0f) - _hoverT) * 0.25f;
            _activeT += ((_active ? 1f : 0f) - _activeT) * 0.25f;
            if (Math.Abs((_hover ? 1 : 0) - _hoverT) < 0.02f && Math.Abs((_active ? 1 : 0) - _activeT) < 0.02f)
            {
                _hoverT = _hover ? 1 : 0;
                _activeT = _active ? 1 : 0;
                _anim.Stop();
            }
            Invalidate();
        };
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; _anim.Start(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _anim.Start(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        Theme.Hq(g);
        var r = new RectangleF(12, 3, Width - 24, Height - 6);
        using var path = Theme.RoundRect(r, 10);

        if (_hoverT > 0.01f)
        {
            using var hb = new SolidBrush(Theme.Alpha(Theme.SurfaceAlt, (int)(160 * _hoverT)));
            g.FillPath(hb, path);
        }
        if (_activeT > 0.01f)
        {
            using var ab = new LinearGradientBrush(r, Theme.Alpha(Theme.Accent, (int)(110 * _activeT)), Theme.Alpha(Theme.Accent2, (int)(25 * _activeT)), LinearGradientMode.Horizontal);
            g.FillPath(ab, path);
            using var bar = Theme.RoundRect(new RectangleF(2, 12, 4, Height - 24), 2);
            using var bb = Theme.AccentBrush(new RectangleF(2, 12, 4, Height - 24));
            g.FillPath(bb, bar);
        }

        var color = Theme.Blend(Theme.TextMuted, Color.White, Math.Max(_activeT, _hoverT * 0.6f));
        Theme.DrawCentered(g, Glyph, Theme.Icon(12f), _active ? Theme.Blend(Theme.Accent2, Color.White, 0.2f) : color, new RectangleF(24, 0, 28, Height));
        Theme.DrawLeft(g, Text, _active ? Theme.Semibold(10.5f) : Font, color, new RectangleF(60, 0, Width - 110, Height));

        if (!string.IsNullOrEmpty(Badge))
        {
            var bs = g.MeasureString(Badge, Theme.Font(8.5f, FontStyle.Bold));
            var br = new RectangleF(Width - 26 - bs.Width - 8, (Height - 20) / 2f, bs.Width + 10, 20);
            using var bp = Theme.RoundRect(br, 10);
            using var bb = new SolidBrush(Theme.Danger);
            g.FillPath(bb, bp);
            Theme.DrawCentered(g, Badge, Theme.Font(8.5f, FontStyle.Bold), Color.White, br);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _anim.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Перемикач (toggle switch) замість стандартного CheckBox.</summary>
public class ToggleSwitch : Control
{
    private readonly System.Windows.Forms.Timer _anim = new() { Interval = 15 };
    private bool _checked;
    private float _t;

    public event EventHandler CheckedChanged;

    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value) return;
            _checked = value;
            _anim.Start();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public ToggleSwitch(string text = "")
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Text = text;
        Font = Theme.Font(10f);
        Size = new Size(240, 30);
        Cursor = Cursors.Hand;
        _anim.Tick += (_, _) =>
        {
            float target = _checked ? 1f : 0f;
            _t += (target - _t) * 0.3f;
            if (Math.Abs(target - _t) < 0.02f) { _t = target; _anim.Stop(); }
            Invalidate();
        };
    }

    protected override void OnClick(EventArgs e) { Checked = !Checked; base.OnClick(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Hq(g);
        var track = new RectangleF(1, (Height - 22) / 2f, 42, 22);
        using var tp = Theme.RoundRect(track, 11);
        using (var off = new SolidBrush(Theme.SurfaceAlt)) g.FillPath(off, tp);
        if (_t > 0.01f)
        {
            using var onAlpha = new SolidBrush(Theme.Alpha(Theme.Accent, (int)(255 * _t)));
            g.FillPath(onAlpha, tp);
        }
        using (var border = new Pen(Theme.Blend(Theme.Border, Theme.Accent, _t))) g.DrawPath(border, tp);
        float knobX = track.X + 3 + (track.Width - 22) * _t;
        using (var kb = new SolidBrush(Theme.Blend(Theme.TextMuted, Color.White, _t)))
            g.FillEllipse(kb, knobX, track.Y + 3, 16, 16);
        Theme.DrawLeft(g, Text, Font, Theme.Text, new RectangleF(52, 0, Width - 52, Height));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _anim.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Сегментований перемикач вкладок.</summary>
public class SegmentedControl : Control
{
    private string[] _items = Array.Empty<string>();
    private int _selected;
    private int _hover = -1;

    public event EventHandler SelectedIndexChanged;

    public string[] Items
    {
        get => _items;
        set { _items = value ?? Array.Empty<string>(); Invalidate(); }
    }

    public int SelectedIndex
    {
        get => _selected;
        set
        {
            if (_selected == value) return;
            _selected = value;
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public SegmentedControl(params string[] items)
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        Items = items;
        Font = Theme.Semibold(9.5f);
        Height = 38;
        Width = items.Length * 130;
        Cursor = Cursors.Hand;
    }

    private RectangleF Seg(int i)
    {
        float w = (Width - 8f) / Math.Max(1, _items.Length);
        return new RectangleF(4 + i * w, 4, w, Height - 8);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        int h = -1;
        for (int i = 0; i < _items.Length; i++) if (Seg(i).Contains(e.Location)) h = i;
        if (h != _hover) { _hover = h; Invalidate(); }
        base.OnMouseMove(e);
    }

    protected override void OnMouseLeave(EventArgs e) { _hover = -1; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        for (int i = 0; i < _items.Length; i++) if (Seg(i).Contains(e.Location)) SelectedIndex = i;
        base.OnMouseClick(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Hq(g);
        using (var bg = Theme.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 10))
        using (var b = new SolidBrush(Theme.Surface))
        using (var p = new Pen(Theme.Border))
        {
            g.FillPath(b, bg);
            g.DrawPath(p, bg);
        }
        for (int i = 0; i < _items.Length; i++)
        {
            var r = Seg(i);
            if (i == _selected)
            {
                using var sp = Theme.RoundRect(r, 8);
                using var sb = Theme.AccentBrush(r);
                g.FillPath(sb, sp);
            }
            else if (i == _hover)
            {
                using var hp = Theme.RoundRect(r, 8);
                using var hb = new SolidBrush(Theme.SurfaceAlt);
                g.FillPath(hb, hp);
            }
            Theme.DrawCentered(g, _items[i], Font, i == _selected ? Color.White : Theme.TextMuted, r);
        }
    }
}
