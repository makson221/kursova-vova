using Dormitory.UI;
using Dormitory.UI.Controls;

namespace Dormitory.Pages;

/// <summary>Базова сторінка: заголовок, панель дій праворуч, панель фільтрів та тіло.</summary>
public abstract class PageBase : UserControl
{
    protected readonly Panel Header;
    protected readonly FlowLayoutPanel Actions;
    protected readonly FlowLayoutPanel Filters;
    protected readonly Panel Body;

    public event EventHandler DataChanged;

    protected PageBase(string title, string subtitle)
    {
        BackColor = Theme.Background;
        ForeColor = Theme.Text;
        Font = Theme.Font(10f);
        DoubleBuffered = true;

        Header = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = Theme.Background };
        var t = Theme.Label(title, 20f, Theme.Text, FontStyle.Bold);
        t.Location = new Point(0, 4);
        var s = Theme.Label(subtitle, 10f, Theme.TextMuted);
        s.Location = new Point(3, 46);
        Actions = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            Dock = DockStyle.Right,
            Width = 0,
            BackColor = Theme.Background,
            Padding = new Padding(0, 14, 0, 0),
            WrapContents = false
        };
        Header.Controls.Add(Actions);
        Header.Controls.Add(t);
        Header.Controls.Add(s);

        Filters = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 0,
            BackColor = Theme.Background,
            WrapContents = false,
            Padding = new Padding(0, 0, 0, 0)
        };

        Body = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };

        Controls.Add(Body);
        Controls.Add(Filters);
        Controls.Add(Header);
    }

    /// <summary>Додає кнопку на панель дій (справа наліво).</summary>
    protected RoundedButton Action(string text, string glyph, ButtonKind kind, Action onClick)
    {
        var b = new RoundedButton(text, glyph, kind) { Height = 42, Margin = new Padding(10, 0, 0, 0) }.AutoWidth();
        b.Click += (_, _) => onClick();
        Actions.Controls.Add(b);
        Actions.Width += b.Width + b.Margin.Left;
        return b;
    }

    /// <summary>Додає елемент на панель фільтрів.</summary>
    protected T Filter<T>(T c, int width) where T : Control
    {
        if (Filters.Height == 0) Filters.Height = 62;
        c.Width = width;
        c.Margin = new Padding(0, 4, 12, 0);
        if (c is ModernComboBox) c.Margin = new Padding(0, 8, 12, 0);
        Filters.Controls.Add(c);
        return c;
    }

    protected Label FilterInfo()
    {
        var l = new Label { AutoSize = true, ForeColor = Theme.TextMuted, Font = Theme.Font(9.5f), Margin = new Padding(6, 16, 0, 0), BackColor = Theme.Background };
        if (Filters.Height == 0) Filters.Height = 62;
        Filters.Controls.Add(l);
        return l;
    }

    public abstract void RefreshData();

    protected void NotifyChanged()
    {
        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    protected void Ok(string text) => Toast.Show(this, text);
    protected void Warn(string text) => Toast.Show(this, text, Theme.Warning, Icons.Warning);
}
