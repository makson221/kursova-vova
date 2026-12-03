using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Reflection;

namespace Dormitory.UI;

/// <summary>Кольорова схема та шрифти застосунку (темна тема «Midnight Violet»).</summary>
public static class Theme
{
    public static readonly Color Sidebar = Color.FromArgb(16, 18, 30);
    public static readonly Color Background = Color.FromArgb(23, 26, 42);
    public static readonly Color Surface = Color.FromArgb(32, 36, 58);
    public static readonly Color SurfaceAlt = Color.FromArgb(41, 46, 73);
    public static readonly Color SurfaceHover = Color.FromArgb(50, 56, 88);
    public static readonly Color Border = Color.FromArgb(57, 63, 98);
    public static readonly Color Text = Color.FromArgb(234, 237, 250);
    public static readonly Color TextMuted = Color.FromArgb(139, 147, 184);
    public static readonly Color Accent = Color.FromArgb(124, 92, 255);
    public static readonly Color Accent2 = Color.FromArgb(0, 194, 255);
    public static readonly Color Success = Color.FromArgb(46, 204, 154);
    public static readonly Color Warning = Color.FromArgb(255, 181, 71);
    public static readonly Color Danger = Color.FromArgb(255, 92, 122);
    public static readonly Color Info = Color.FromArgb(77, 163, 255);
    public static readonly Color Pink = Color.FromArgb(255, 111, 207);

    public const string FontName = "Segoe UI";
    public const string IconFontName = "Segoe MDL2 Assets";

    private static readonly Dictionary<string, Font> Fonts = new();

    public static Font Font(float size, FontStyle style = FontStyle.Regular) => Get(FontName, size, style);
    public static Font Semibold(float size) => Get("Segoe UI Semibold", size, FontStyle.Regular);
    public static Font Icon(float size) => Get(IconFontName, size, FontStyle.Regular);

    private static Font Get(string name, float size, FontStyle style)
    {
        var key = $"{name}|{size}|{style}";
        if (!Fonts.TryGetValue(key, out var f))
        {
            f = new Font(name, size, style, GraphicsUnit.Point);
            Fonts[key] = f;
        }
        return f;
    }

    public static GraphicsPath RoundRect(RectangleF r, float radius)
    {
        var path = new GraphicsPath();
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        if (d <= 1f)
        {
            path.AddRectangle(r);
            return path;
        }
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static Color Blend(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(
            (int)(a.A + (b.A - a.A) * t),
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }

    public static Color Alpha(Color c, int a) => Color.FromArgb(Math.Clamp(a, 0, 255), c);

    public static void Hq(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
    }

    public static LinearGradientBrush AccentBrush(RectangleF r, float lighten = 0f)
    {
        var rect = r.Width < 1 || r.Height < 1 ? new RectangleF(r.X, r.Y, 2, 2) : r;
        return new LinearGradientBrush(rect,
            Blend(Accent, Color.White, lighten),
            Blend(Accent2, Color.White, lighten),
            LinearGradientMode.ForwardDiagonal);
    }

    public static void DoubleBuffer(Control c) =>
        typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(c, true);

    public static Label Label(string text, float size = 10f, Color? color = null, FontStyle style = FontStyle.Regular)
        => new()
        {
            Text = text,
            AutoSize = true,
            Font = Font(size, style),
            ForeColor = color ?? Text,
            BackColor = Color.Transparent
        };

    /// <summary>Центрований малюнок тексту в прямокутнику.</summary>
    public static void DrawCentered(Graphics g, string text, Font font, Color color, RectangleF r)
    {
        // гліф іконки (приватна зона Unicode) малюємо без обрізання та з запасом по ширині
        bool icon = text != null && text.Length == 1 && text[0] >= '\uE000' && text[0] <= '\uF8FF';
        if (icon) r = RectangleF.Inflate(r, 14, 0);
        using var sf = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = icon ? StringTrimming.None : StringTrimming.EllipsisCharacter,
            FormatFlags = icon ? StringFormatFlags.NoWrap | StringFormatFlags.NoClip : StringFormatFlags.NoWrap
        };
        using var b = new SolidBrush(color);
        g.DrawString(text, font, b, r, sf);
    }

    public static void DrawLeft(Graphics g, string text, Font font, Color color, RectangleF r)
    {
        using var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        using var b = new SolidBrush(color);
        g.DrawString(text, font, b, r, sf);
    }
}

/// <summary>Гліфи шрифту Segoe MDL2 Assets.</summary>
public static class Icons
{
    public const string Home = "";
    public const string People = "";
    public const string Rooms = "";
    public const string Payment = "";
    public const string Repair = "";
    public const string Report = "";
    public const string Chart = "";
    public const string Users = "";
    public const string Logout = "";
    public const string Close = "";
    public const string Minimize = "";
    public const string Maximize = "";
    public const string Restore = "";
    public const string Search = "";
    public const string Add = "";
    public const string Edit = "";
    public const string Delete = "";
    public const string Lock = "";
    public const string Contact = "";
    public const string Check = "";
    public const string Calendar = "";
    public const string Money = "";
    public const string Warning = "";
    public const string Info = "";
    public const string Export = "";
    public const string Save = "";
    public const string Print = "";
    public const string Refresh = "";
    public const string SettleIn = "";
    public const string Evict = "";
    public const string Bed = "";
    public const string ChevronDown = "";
    public const string Document = "";
    public const string Clock = "";
    public const string Building = "";
    public const string Shield = "";
    public const string Play = "";
}
