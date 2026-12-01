using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Dormitory.UI.Controls;

/// <summary>
/// Форма без системної рамки: тінь, заокруглені кути (Windows 11), перетягування та зміна розміру.
/// </summary>
public class BorderlessForm : Form
{
    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    private const int WM_NCHITTEST = 0x84;
    private const int WM_NCLBUTTONDOWN = 0xA1;
    private const int HTCAPTION = 2;

    [DefaultValue(false)]
    public bool Resizable { get; set; }

    public BorderlessForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        BackColor = Theme.Background;
        ForeColor = Theme.Text;
        Font = Theme.Font(10f);
        StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true;
        AutoScaleMode = AutoScaleMode.None;
        Padding = new Padding(1);
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ClassStyle |= 0x20000;  // CS_DROPSHADOW
            cp.Style |= 0x20000;       // WS_MINIMIZEBOX — згортання по кліку на панелі задач
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            int round = 2; // DWMWCP_ROUND
            DwmSetWindowAttribute(Handle, 33, ref round, sizeof(int));
            int dark = 1;  // темна тема для системних елементів
            DwmSetWindowAttribute(Handle, 20, ref dark, sizeof(int));
        }
        catch { /* Windows 10 і старіші — просто ігноруємо */ }
    }

    /// <summary>Дозволяє перетягувати вікно за вказаний елемент.</summary>
    public void EnableDrag(Control c)
    {
        c.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            if (e.Clicks == 2 && Resizable)
            {
                ToggleMaximize();
                return;
            }
            ReleaseCapture();
            SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
        };
    }

    public void ToggleMaximize()
    {
        if (WindowState == FormWindowState.Maximized)
        {
            WindowState = FormWindowState.Normal;
        }
        else
        {
            MaximizedBounds = Screen.FromHandle(Handle).WorkingArea;
            WindowState = FormWindowState.Maximized;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_NCHITTEST && Resizable && WindowState == FormWindowState.Normal)
        {
            base.WndProc(ref m);
            long lp = m.LParam.ToInt64();
            var p = PointToClient(new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF)));
            const int grip = 6;
            bool l = p.X <= grip, r = p.X >= ClientSize.Width - grip;
            bool t = p.Y <= grip, b = p.Y >= ClientSize.Height - grip;
            if (t && l) m.Result = 13;
            else if (t && r) m.Result = 14;
            else if (b && l) m.Result = 16;
            else if (b && r) m.Result = 17;
            else if (l) m.Result = 10;
            else if (r) m.Result = 11;
            else if (t) m.Result = 12;
            else if (b) m.Result = 15;
            return;
        }
        base.WndProc(ref m);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(Theme.Border);
        e.Graphics.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
    }
}

/// <summary>Кнопка керування вікном (згорнути / розгорнути / закрити).</summary>
public class WindowButton : Control
{
    private bool _hover;
    public string Glyph { get; set; }
    public bool IsClose { get; set; }

    public WindowButton(string glyph, bool isClose = false)
    {
        Glyph = glyph;
        IsClose = isClose;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Size = new Size(46, 36);
        Cursor = Cursors.Hand;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        Theme.Hq(g);
        if (_hover)
        {
            using var b = new SolidBrush(IsClose ? Theme.Danger : Theme.SurfaceHover);
            using var path = Theme.RoundRect(new RectangleF(4, 4, Width - 8, Height - 8), 8);
            g.FillPath(b, path);
        }
        Theme.DrawCentered(g, Glyph, Theme.Icon(9f), _hover && IsClose ? Color.White : Theme.TextMuted, ClientRectangle);
    }
}
