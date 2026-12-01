using System.Globalization;

namespace Dormitory.UI.Controls;

/// <summary>Рамка для поля вводу: заокруглена, підсвічується акцентом при фокусі.</summary>
public class FieldFrame : Panel
{
    private bool _focused;
    protected Control Inner;
    protected string LeftGlyph;
    protected Label RightIcon;

    public FieldFrame()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.SurfaceAlt;
        ForeColor = Theme.Text;
        Height = 40;
        Width = 220;
    }

    protected void Attach(Control c)
    {
        Inner = c;
        c.GotFocus += (_, _) => { _focused = true; Invalidate(); };
        c.LostFocus += (_, _) => { _focused = false; Invalidate(); };
        Controls.Add(c);
        Click += (_, _) => c.Focus();
    }

    protected void SetRightIcon(string glyph, Action onClick)
    {
        RightIcon = new Label
        {
            Text = glyph,
            Font = Theme.Icon(10.5f),
            ForeColor = Theme.TextMuted,
            BackColor = Theme.SurfaceAlt,
            TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(30, 30),
            Cursor = Cursors.Hand
        };
        RightIcon.MouseEnter += (_, _) => RightIcon.ForeColor = Theme.Accent2;
        RightIcon.MouseLeave += (_, _) => RightIcon.ForeColor = Theme.TextMuted;
        RightIcon.Click += (_, _) => onClick();
        Controls.Add(RightIcon);
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (Inner == null) return;
        int left = string.IsNullOrEmpty(LeftGlyph) ? 12 : 36;
        int right = RightIcon != null ? 38 : 12;
        if (Inner is TextBox { Multiline: true })
        {
            Inner.SetBounds(left, 9, Width - left - right, Height - 18);
        }
        else
        {
            Inner.SetBounds(left, (Height - Inner.Height) / 2, Width - left - right, Inner.Height);
        }
        RightIcon?.SetBounds(Width - 36, (Height - 30) / 2, 30, 30);
    }

    protected override void OnPaintBackground(PaintEventArgs e) => e.Graphics.Clear(Parent?.BackColor ?? Theme.Background);

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Hq(g);
        var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using var path = Theme.RoundRect(r, 9);
        using (var b = new SolidBrush(Theme.SurfaceAlt)) g.FillPath(b, path);
        using (var p = new Pen(_focused ? Theme.Accent : Theme.Border, _focused ? 1.6f : 1f)) g.DrawPath(p, path);
        if (!string.IsNullOrEmpty(LeftGlyph))
            Theme.DrawCentered(g, LeftGlyph, Theme.Icon(10f), _focused ? Theme.Accent2 : Theme.TextMuted, new RectangleF(6, 0, 30, Height));
    }
}

/// <summary>Текстове поле в стилі теми.</summary>
public class ModernTextBox : FieldFrame
{
    public readonly TextBox Box = new()
    {
        BorderStyle = BorderStyle.None,
        BackColor = Theme.SurfaceAlt,
        ForeColor = Theme.Text,
        Font = Theme.Font(10.5f)
    };

    public ModernTextBox(string placeholder = "", string glyph = null)
    {
        LeftGlyph = glyph;
        Box.PlaceholderText = placeholder;
        Box.TextChanged += (_, e) => OnTextChanged(e);
        Box.KeyDown += (_, e) => OnKeyDown(e);
        Attach(Box);
    }

    public override string Text
    {
        get => Box.Text;
        set => Box.Text = value ?? "";
    }

    public string Placeholder { get => Box.PlaceholderText; set => Box.PlaceholderText = value; }
    public bool Password { get => Box.UseSystemPasswordChar; set => Box.UseSystemPasswordChar = value; }
    public bool ReadOnly { get => Box.ReadOnly; set => Box.ReadOnly = value; }
    public int MaxLength { get => Box.MaxLength; set => Box.MaxLength = value; }

    public bool Multiline
    {
        get => Box.Multiline;
        set
        {
            Box.Multiline = value;
            Box.ScrollBars = value ? ScrollBars.Vertical : ScrollBars.None;
            PerformLayout();
        }
    }

    public new void Focus() => Box.Focus();
}

/// <summary>Поле для введення числа (з валідацією).</summary>
public class NumberBox : ModernTextBox
{
    public bool AllowDecimal { get; set; }

    public NumberBox(string placeholder = "", bool allowDecimal = false) : base(placeholder)
    {
        AllowDecimal = allowDecimal;
        Box.KeyPress += (_, e) =>
        {
            if (char.IsControl(e.KeyChar) || char.IsDigit(e.KeyChar)) return;
            if (AllowDecimal && (e.KeyChar == ',' || e.KeyChar == '.') && !Box.Text.Contains(',') && !Box.Text.Contains('.')) return;
            e.Handled = true;
        };
    }

    public bool TryGetValue(out decimal value) =>
        decimal.TryParse(Box.Text.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out value);

    public decimal Value
    {
        get => TryGetValue(out var v) ? v : 0;
        set => Box.Text = AllowDecimal ? value.ToString("0.##", CultureInfo.InvariantCulture) : ((long)value).ToString();
    }
}

/// <summary>Поле дати: введення з клавіатури у форматі дд.мм.рррр або вибір із календаря.</summary>
public class DateBox : ModernTextBox
{
    private static readonly string[] Formats = { "dd.MM.yyyy", "d.M.yyyy", "dd.MM.yy", "d.M.yy", "ddMMyyyy" };

    public DateBox() : base("дд.мм.рррр")
    {
        Box.MaxLength = 10;
        SetRightIcon(Icons.Calendar, ShowCalendar);
        Value = DateTime.Today;
    }

    public DateTime? Value
    {
        get => DateTime.TryParseExact(Box.Text.Trim(), Formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
        set => Box.Text = value?.ToString("dd.MM.yyyy") ?? "";
    }

    private void ShowCalendar()
    {
        var cal = new MonthCalendar { MaxSelectionCount = 1, ShowToday = true, ShowTodayCircle = true };
        if (Value is { } current) cal.SetDate(current);
        var host = new ToolStripControlHost(cal) { Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false, Size = cal.Size };
        var drop = new ToolStripDropDown { Padding = Padding.Empty, BackColor = Theme.Surface };
        drop.Items.Add(host);
        cal.DateSelected += (_, e) =>
        {
            Value = e.Start;
            drop.Close();
        };
        drop.Closed += (_, _) => drop.Dispose();
        drop.Show(this, new Point(0, Height + 2));
    }
}

/// <summary>Випадаючий список у темній темі (повністю перемальовується).</summary>
public class ModernComboBox : ComboBox
{
    public ModernComboBox()
    {
        DrawMode = DrawMode.OwnerDrawFixed;
        DropDownStyle = ComboBoxStyle.DropDownList;
        FlatStyle = FlatStyle.Flat;
        BackColor = Theme.SurfaceAlt;
        ForeColor = Theme.Text;
        Font = Theme.Font(10.5f);
        ItemHeight = 30;
        Width = 200;
        IntegralHeight = false;
        MaxDropDownItems = 12;
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        bool edit = (e.State & DrawItemState.ComboBoxEdit) != 0;
        bool selected = (e.State & DrawItemState.Selected) != 0 && !edit;
        using (var b = new SolidBrush(selected ? Theme.Accent : Theme.SurfaceAlt))
            e.Graphics.FillRectangle(b, e.Bounds);
        var text = GetItemText(Items[e.Index]);
        var r = new Rectangle(e.Bounds.X + (edit ? 6 : 10), e.Bounds.Y, e.Bounds.Width - 12, e.Bounds.Height);
        TextRenderer.DrawText(e.Graphics, text, Font, r, selected ? Color.White : Theme.Text,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    protected override void OnSelectedIndexChanged(EventArgs e)
    {
        base.OnSelectedIndexChanged(e);
        Invalidate();
    }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg != 0x000F) return; // WM_PAINT — домальовуємо власну рамку та стрілку
        using var g = Graphics.FromHwnd(Handle);
        var r = ClientRectangle;
        using (var bg = new Pen(Theme.SurfaceAlt, 3)) g.DrawRectangle(bg, 1, 1, r.Width - 3, r.Height - 3);
        var arrow = new Rectangle(r.Width - 28, 1, 27, r.Height - 2);
        using (var ab = new SolidBrush(Theme.SurfaceAlt)) g.FillRectangle(ab, arrow);
        TextRenderer.DrawText(g, Icons.ChevronDown, Theme.Icon(8f), arrow, Focused || DroppedDown ? Theme.Accent2 : Theme.TextMuted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        using var p = new Pen(Focused || DroppedDown ? Theme.Accent : Theme.Border);
        g.DrawRectangle(p, 0, 0, r.Width - 1, r.Height - 1);
    }
}
