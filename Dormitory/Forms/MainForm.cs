using System.Drawing.Drawing2D;
using Dormitory.Data;
using Dormitory.Dialogs;
using Dormitory.Models;
using Dormitory.Pages;
using Dormitory.Services;
using Dormitory.UI;
using Dormitory.UI.Controls;

namespace Dormitory.Forms;

/// <summary>Головне вікно: бічне меню, власний заголовок, область сторінок.</summary>
public class MainForm : BorderlessForm
{
    private readonly User _user;
    private readonly Panel _content;
    private readonly Label _pageTitle, _clock;
    private readonly WindowButton _maxBtn;
    private readonly List<(SidebarButton Button, Func<PageBase> Factory)> _nav = new();
    private readonly Dictionary<SidebarButton, PageBase> _pages = new();
    private SidebarButton _requestsBtn;
    private PageBase _current;

    public bool LoggedOut { get; private set; }

    public MainForm(User user)
    {
        _user = user;
        Text = "DormHub — Студентський гуртожиток";
        Size = new Size(1360, 820);
        MinimumSize = new Size(1150, 700);
        Resizable = true;
        Padding = new Padding(1);

        // ── Контент ──
        _content = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background, Padding = new Padding(28, 8, 28, 24) };

        // ── Верхня панель ──
        var top = new Panel { Dock = DockStyle.Top, Height = 56, BackColor = Theme.Background };
        EnableDrag(top);
        _pageTitle = new Label { AutoSize = true, Font = Theme.Font(9.5f), ForeColor = Theme.TextMuted, Location = new Point(30, 19), BackColor = Color.Transparent };
        EnableDrag(_pageTitle);
        _clock = new Label { AutoSize = true, Font = Theme.Font(9.5f), ForeColor = Theme.TextMuted, BackColor = Color.Transparent, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        var close = new WindowButton(Icons.Close, true) { Anchor = AnchorStyles.Top | AnchorStyles.Right };
        _maxBtn = new WindowButton(Icons.Maximize) { Anchor = AnchorStyles.Top | AnchorStyles.Right };
        var min = new WindowButton(Icons.Minimize) { Anchor = AnchorStyles.Top | AnchorStyles.Right };
        close.Click += (_, _) => Close();
        _maxBtn.Click += (_, _) => ToggleMaximize();
        min.Click += (_, _) => WindowState = FormWindowState.Minimized;
        top.Controls.AddRange(new Control[] { _pageTitle, _clock, min, _maxBtn, close });
        top.Resize += (_, _) =>
        {
            close.Location = new Point(top.Width - 52, 10);
            _maxBtn.Location = new Point(top.Width - 100, 10);
            min.Location = new Point(top.Width - 148, 10);
            _clock.Location = new Point(top.Width - 170 - _clock.Width, 19);
        };

        var timer = new System.Windows.Forms.Timer { Interval = 1000 };
        timer.Tick += (_, _) => UpdateClock();
        timer.Start();
        UpdateClock();

        // ── Бічне меню ──
        var sidebar = BuildSidebar();

        Controls.Add(_content);
        Controls.Add(top);
        Controls.Add(sidebar);

        Resize += (_, _) => _maxBtn.Glyph = WindowState == FormWindowState.Maximized ? Icons.Restore : Icons.Maximize;
        Shown += (_, _) => Navigate(_nav[0].Button);
        FormClosing += (_, _) => DataStore.Save();

        KeyPreview = true;
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.F5) { _current?.RefreshData(); e.Handled = true; }
            if (e.Control && e.KeyCode >= Keys.D1 && e.KeyCode <= Keys.D9)
            {
                int i = e.KeyCode - Keys.D1;
                if (i < _nav.Count) Navigate(_nav[i].Button);
            }
        };
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;
        string[] days = { "неділя", "понеділок", "вівторок", "середа", "четвер", "п'ятниця", "субота" };
        _clock.Text = $"{days[(int)now.DayOfWeek]}, {now:dd.MM.yyyy}   {now:HH:mm:ss}";
        _clock.Left = _clock.Parent == null ? 0 : _clock.Parent.Width - 170 - _clock.Width;
    }

    private Panel BuildSidebar()
    {
        var side = new SidebarPanel { Dock = DockStyle.Left, Width = 260 };
        EnableDrag(side);

        var logo = new LogoControl { Location = new Point(0, 18), Size = new Size(260, 64) };
        EnableDrag(logo);
        side.Controls.Add(logo);

        var section = new Label { Text = "МЕНЮ", Font = Theme.Font(8f, FontStyle.Bold), ForeColor = Theme.Alpha(Theme.TextMuted, 255), Location = new Point(28, 104), AutoSize = true, BackColor = Theme.Sidebar };
        side.Controls.Add(section);

        int y = 128;
        void Add(string text, string glyph, Func<PageBase> factory)
        {
            var b = new SidebarButton(text, glyph) { Location = new Point(0, y), Width = 260 };
            b.Click += (_, _) => Navigate(b);
            side.Controls.Add(b);
            _nav.Add((b, factory));
            y += 50;
            if (glyph == Icons.Repair) _requestsBtn = b;
        }

        Add("Головна", Icons.Home, () => new DashboardPage());
        Add("Студенти", Icons.People, () => new StudentsPage());
        Add("Кімнати", Icons.Rooms, () => new RoomsPage());
        Add("Оплата", Icons.Payment, () => new PaymentsPage());
        Add("Заявки на ремонт", Icons.Repair, () => new RequestsPage());
        Add("Звіти", Icons.Report, () => new ReportsPage());
        if (_user.Role == UserRole.Admin)
            Add("Користувачі", Icons.Users, () => new UsersPage(_user));

        // Картка користувача внизу
        var userCard = new UserCard(_user) { Size = new Size(228, 64), Anchor = AnchorStyles.Left | AnchorStyles.Bottom };
        var logout = new RoundedButton("Вийти", Icons.Logout, ButtonKind.Ghost) { Size = new Size(228, 38), Anchor = AnchorStyles.Left | AnchorStyles.Bottom };
        logout.Click += (_, _) =>
        {
            if (!MessageDialog.Confirm(this, "Вихід із системи", "Завершити сеанс роботи?", "Вийти", false)) return;
            LoggedOut = true;
            DataStore.Log($"Вихід користувача {_user.Login}", "user");
            Close();
        };
        side.Controls.Add(userCard);
        side.Controls.Add(logout);
        side.Resize += (_, _) =>
        {
            logout.Location = new Point(16, side.Height - 56);
            userCard.Location = new Point(16, side.Height - 130);
        };
        return side;
    }

    private void Navigate(SidebarButton button)
    {
        foreach (var n in _nav) n.Button.Active = n.Button == button;
        if (!_pages.TryGetValue(button, out var page))
        {
            page = _nav.First(n => n.Button == button).Factory();
            page.Dock = DockStyle.Fill;
            page.DataChanged += (_, _) => UpdateBadges();
            _pages[button] = page;
        }

        SuspendLayout();
        _content.Controls.Clear();
        _content.Controls.Add(page);
        ResumeLayout();
        _current = page;
        page.RefreshData();
        _pageTitle.Text = $"DormHub  /  {button.Text}";
        UpdateBadges();
    }

    private void UpdateBadges()
    {
        if (_requestsBtn == null) return;
        int open = DataStore.Db.Requests.Count(r => r.Status == RequestStatus.New);
        _requestsBtn.Badge = open > 0 ? open.ToString() : null;
        _requestsBtn.Invalidate();
    }

    // ───────── допоміжні контроли бічної панелі ─────────

    private class SidebarPanel : Panel
    {
        public SidebarPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Sidebar;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using var p = new Pen(Theme.Alpha(Theme.Border, 120));
            e.Graphics.DrawLine(p, Width - 1, 0, Width - 1, Height);
        }
    }

    private class LogoControl : Control
    {
        public LogoControl()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.Sidebar;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            Theme.Hq(g);
            var ir = new RectangleF(24, 8, 46, 46);
            using (var ip = Theme.RoundRect(ir, 13))
            using (var ib = Theme.AccentBrush(ir))
                g.FillPath(ib, ip);
            Theme.DrawCentered(g, Icons.Home, Theme.Icon(17f), Color.White, ir);
            Theme.DrawLeft(g, "DormHub", Theme.Font(17f, FontStyle.Bold), Theme.Text, new RectangleF(80, 4, 170, 32));
            Theme.DrawLeft(g, "студентський гуртожиток", Theme.Font(8.5f), Theme.TextMuted, new RectangleF(82, 32, 170, 20));
        }
    }

    private class UserCard : Control
    {
        private readonly User _u;

        public UserCard(User u)
        {
            _u = u;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = Theme.Sidebar;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            Theme.Hq(g);
            using (var path = Theme.RoundRect(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 12))
            using (var b = new SolidBrush(Theme.Surface))
                g.FillPath(b, path);
            var av = new RectangleF(12, 12, 40, 40);
            using (var ab = new LinearGradientBrush(av, Theme.Pink, Theme.Accent, 45f)) g.FillEllipse(ab, av);
            var initials = string.Concat(_u.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(w => w[0]));
            Theme.DrawCentered(g, initials, Theme.Font(11f, FontStyle.Bold), Color.White, av);
            Theme.DrawLeft(g, _u.FullName, Theme.Semibold(9.5f), Theme.Text, new RectangleF(60, 12, Width - 66, 20));
            Theme.DrawLeft(g, _u.Role.Text(), Theme.Font(8.5f), Theme.Accent2, new RectangleF(60, 32, Width - 66, 18));
        }
    }
}
