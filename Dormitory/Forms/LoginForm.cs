using System.Drawing.Drawing2D;
using Dormitory.Data;
using Dormitory.Models;
using Dormitory.UI;
using Dormitory.UI.Controls;

namespace Dormitory.Forms;

/// <summary>Вікно авторизації: ліворуч — градієнтна ілюстрація, праворуч — форма входу.</summary>
public class LoginForm : BorderlessForm
{
    private readonly ModernTextBox _login, _password;
    private readonly Label _error;
    private readonly ArtPanel _art;
    private int _attempts;

    public User User { get; private set; }

    public LoginForm()
    {
        Size = new Size(900, 540);
        Text = "DormHub — Вхід";

        _art = new ArtPanel { Dock = DockStyle.Left, Width = 400 };
        EnableDrag(_art);

        var right = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        EnableDrag(right);

        var close = new WindowButton(Icons.Close, true) { Location = new Point(440, 10) };
        close.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        var min = new WindowButton(Icons.Minimize) { Location = new Point(392, 10) };
        min.Click += (_, _) => WindowState = FormWindowState.Minimized;

        var title = Theme.Label("Вітаємо!", 22f, Theme.Text, FontStyle.Bold);
        title.Location = new Point(60, 90);
        var sub = Theme.Label("Увійдіть до системи керування гуртожитком", 10.5f, Theme.TextMuted);
        sub.Location = new Point(63, 140);

        var l1 = Theme.Label("Логін", 9.5f, Theme.TextMuted);
        l1.Location = new Point(62, 190);
        _login = new ModernTextBox("Введіть логін", Icons.Contact) { Location = new Point(60, 214), Size = new Size(380, 46) };

        var l2 = Theme.Label("Пароль", 9.5f, Theme.TextMuted);
        l2.Location = new Point(62, 276);
        _password = new ModernTextBox("Введіть пароль", Icons.Lock) { Location = new Point(60, 300), Size = new Size(380, 46), Password = true };

        _error = new Label
        {
            Location = new Point(60, 354),
            Size = new Size(380, 24),
            ForeColor = Theme.Danger,
            Font = Theme.Font(9.5f),
            BackColor = Color.Transparent
        };

        var btn = new RoundedButton("Увійти", Icons.Play) { Location = new Point(60, 384), Size = new Size(380, 48), Radius = 12 };
        btn.Click += (_, _) => DoLogin();

        var hint = Theme.Label("Демо-доступ:  admin / admin   ·   komendant / 1234", 9f, Theme.Alpha(Theme.TextMuted, 255));
        hint.Location = new Point(62, 452);

        right.Controls.AddRange(new Control[] { close, min, title, sub, l1, _login, l2, _password, _error, btn, hint });
        Controls.Add(right);
        Controls.Add(_art);

        _login.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { _password.Focus(); e.SuppressKeyPress = true; } };
        _password.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { DoLogin(); e.SuppressKeyPress = true; } };
        Shown += (_, _) => _login.Focus();
    }

    private void DoLogin()
    {
        if (string.IsNullOrWhiteSpace(_login.Text) || string.IsNullOrEmpty(_password.Text))
        {
            _error.Text = "Заповніть логін і пароль.";
            return;
        }
        var user = DataStore.Authenticate(_login.Text, _password.Text);
        if (user == null)
        {
            _attempts++;
            _error.Text = _attempts >= 3 ? $"Невірні дані (спроба {_attempts}). Перевірте розкладку клавіатури." : "Невірний логін або пароль.";
            _password.Text = "";
            _password.Focus();
            Shake();
            return;
        }
        User = user;
        DataStore.Log($"Вхід користувача {user.Login}", "user");
        DataStore.Save();
        DialogResult = DialogResult.OK;
        Close();
    }

    private void Shake()
    {
        var start = Location;
        int step = 0;
        var t = new System.Windows.Forms.Timer { Interval = 20 };
        t.Tick += (_, _) =>
        {
            step++;
            Location = new Point(start.X + (int)(Math.Sin(step * 1.6) * 8 * (1 - step / 14.0)), start.Y);
            if (step >= 14) { t.Stop(); t.Dispose(); Location = start; }
        };
        t.Start();
    }

    /// <summary>Декоративна ліва частина з градієнтом, «будиночком» та колами.</summary>
    private class ArtPanel : Panel
    {
        public ArtPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Theme.Hq(g);
            var r = ClientRectangle;
            using (var bg = new LinearGradientBrush(r, Color.FromArgb(91, 60, 230), Color.FromArgb(0, 160, 230), 55f))
                g.FillRectangle(bg, r);

            using (var c1 = new SolidBrush(Color.FromArgb(28, 255, 255, 255)))
            {
                g.FillEllipse(c1, -80, -60, 260, 260);
                g.FillEllipse(c1, r.Width - 140, r.Height - 170, 260, 260);
                g.FillEllipse(c1, r.Width - 90, 60, 60, 60);
            }
            using (var ring = new Pen(Color.FromArgb(50, 255, 255, 255), 2))
                g.DrawEllipse(ring, 40, r.Height - 150, 110, 110);

            // стилізований гуртожиток
            float bx = 110, by = 150, bw = 180, bh = 170;
            using (var house = new SolidBrush(Color.FromArgb(235, 255, 255, 255)))
            {
                using var bp = Theme.RoundRect(new RectangleF(bx, by, bw, bh), 14);
                g.FillPath(house, bp);
            }
            using (var roof = new SolidBrush(Color.FromArgb(40, 20, 60)))
            {
                var pts = new[] { new PointF(bx - 16, by + 6), new PointF(bx + bw / 2, by - 56), new PointF(bx + bw + 16, by + 6) };
                g.FillPolygon(roof, pts);
            }
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < 4; col++)
                {
                    var wr = new RectangleF(bx + 18 + col * 40, by + 18 + row * 42, 26, 26);
                    using var wp = Theme.RoundRect(wr, 6);
                    bool lit = (row * 4 + col) % 3 != 1;
                    using var wb = new SolidBrush(lit ? Color.FromArgb(255, 196, 80) : Color.FromArgb(120, 110, 200));
                    g.FillPath(wb, wp);
                }

            Theme.DrawCentered(g, "DormHub", Theme.Font(26f, FontStyle.Bold), Color.White, new RectangleF(0, by + bh + 24, r.Width, 50));
            Theme.DrawCentered(g, "Автоматизована система", Theme.Font(11f), Color.FromArgb(225, 255, 255, 255), new RectangleF(0, by + bh + 74, r.Width, 24));
            Theme.DrawCentered(g, "студентського гуртожитку", Theme.Font(11f), Color.FromArgb(225, 255, 255, 255), new RectangleF(0, by + bh + 96, r.Width, 24));
        }
    }
}
