using Dormitory.UI;
using Dormitory.UI.Controls;

namespace Dormitory.Dialogs;

/// <summary>Стилізоване вікно повідомлення / підтвердження замість MessageBox.</summary>
public class MessageDialog : BorderlessForm
{
    private readonly string _glyph;
    private readonly Color _color;
    private readonly string _title;

    private MessageDialog(string title, string text, string glyph, Color color, bool confirm, string okText)
    {
        _glyph = glyph;
        _color = color;
        _title = title;
        Width = 460;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;

        var lbl = new Label
        {
            Text = text,
            Font = Theme.Font(10f),
            ForeColor = Theme.TextMuted,
            AutoSize = true,
            MaximumSize = new Size(Width - 120, 0),
            Location = new Point(96, 62),
            BackColor = Color.Transparent
        };
        Controls.Add(lbl);
        int btnTop = Math.Max(110, lbl.Bottom + 26);
        Height = btnTop + 64;

        var ok = new RoundedButton(okText, null, confirm && color == Theme.Danger ? ButtonKind.Danger : ButtonKind.Primary)
        { DialogResult = DialogResult.OK, Size = new Size(120, 40) };
        ok.Location = new Point(Width - ok.Width - 24, btnTop);
        Controls.Add(ok);
        AcceptButton = ok;

        if (confirm)
        {
            var cancel = new RoundedButton("Скасувати", null, ButtonKind.Secondary) { DialogResult = DialogResult.Cancel, Size = new Size(120, 40) };
            cancel.Location = new Point(ok.Left - cancel.Width - 10, btnTop);
            Controls.Add(cancel);
            CancelButton = cancel;
        }
        else
        {
            CancelButton = ok;
        }
        EnableDrag(this);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        Theme.Hq(g);
        var ir = new RectangleF(28, 26, 50, 50);
        using (var b = new SolidBrush(Theme.Alpha(_color, 45))) g.FillEllipse(b, ir);
        Theme.DrawCentered(g, _glyph, Theme.Icon(17f), _color, ir);
        Theme.DrawLeft(g, _title, Theme.Semibold(13f), Theme.Text, new RectangleF(96, 24, Width - 120, 32));
    }

    public static bool Confirm(IWin32Window owner, string title, string text, string okText = "Так", bool danger = true)
    {
        using var d = new MessageDialog(title, text, danger ? Icons.Warning : Icons.Info, danger ? Theme.Danger : Theme.Accent2, true, okText);
        return d.ShowDialog(owner) == DialogResult.OK;
    }

    public static void Info(IWin32Window owner, string title, string text)
    {
        using var d = new MessageDialog(title, text, Icons.Info, Theme.Accent2, false, "Гаразд");
        d.ShowDialog(owner);
    }

    public static void Error(IWin32Window owner, string title, string text)
    {
        using var d = new MessageDialog(title, text, Icons.Warning, Theme.Danger, false, "Зрозуміло");
        d.ShowDialog(owner);
    }
}

/// <summary>Базове вікно редагування: заголовок, сітка полів, кнопки збереження/скасування.</summary>
public abstract class EditDialog : BorderlessForm
{
    private readonly FlowLayoutPanel _fields;
    private readonly Label _error;
    private readonly string _title, _glyph;
    protected readonly RoundedButton SaveButton;
    private const int HeaderH = 74, FooterH = 76, Pad = 26, Gap = 16;

    protected EditDialog(string title, string glyph, int width = 600)
    {
        _title = title;
        _glyph = glyph;
        Width = width;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        KeyPreview = true;

        var close = new WindowButton(Icons.Close, true) { Location = new Point(Width - 54, 12) };
        close.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        Controls.Add(close);

        _fields = new FlowLayoutPanel
        {
            Location = new Point(Pad, HeaderH),
            Width = Width - Pad * 2 + Gap,
            BackColor = Theme.Background,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = Padding.Empty,
            Margin = Padding.Empty
        };
        Controls.Add(_fields);

        _error = new Label
        {
            AutoSize = false,
            ForeColor = Theme.Danger,
            Font = Theme.Font(9.5f),
            BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft
        };
        Controls.Add(_error);

        SaveButton = new RoundedButton("Зберегти", Icons.Save) { Size = new Size(140, 42) };
        SaveButton.Click += (_, _) => TrySave();
        Controls.Add(SaveButton);
        var cancel = new RoundedButton("Скасувати", null, ButtonKind.Secondary) { Size = new Size(120, 42), DialogResult = DialogResult.Cancel };
        cancel.Tag = "cancel";
        Controls.Add(cancel);
        CancelButton = cancel;

        EnableDrag(this);
    }

    /// <summary>Додає поле. full = на всю ширину, інакше — половина рядка.</summary>
    protected T Field<T>(string caption, T control, bool full = false, int height = 0) where T : Control
    {
        int inner = _fields.Width - Gap;
        int w = full ? inner : (inner - Gap) / 2;
        var host = new Panel { Width = w, Height = 70 + Math.Max(0, height - 40), Margin = new Padding(0, 0, Gap, 4), BackColor = Theme.Background };
        var lbl = new Label { Text = caption, ForeColor = Theme.TextMuted, Font = Theme.Font(9f), Location = new Point(2, 0), AutoSize = true, BackColor = Color.Transparent };
        control.Location = new Point(0, 24);
        control.Width = w;
        if (height > 0) control.Height = height;
        else if (control is not ToggleSwitch) control.Height = Math.Max(control.Height, 40);
        host.Controls.Add(lbl);
        host.Controls.Add(control);
        _fields.Controls.Add(host);
        return control;
    }

    /// <summary>Додає довільний інформаційний рядок.</summary>
    protected Label Note(string text, Color? color = null)
    {
        var lbl = new Label
        {
            Text = text,
            AutoSize = false,
            Width = _fields.Width - Gap,
            Height = 46,
            ForeColor = color ?? Theme.Accent2,
            Font = Theme.Font(9.5f),
            BackColor = Theme.Background,
            Margin = new Padding(0, 0, Gap, 6),
            TextAlign = ContentAlignment.MiddleLeft
        };
        _fields.Controls.Add(lbl);
        return lbl;
    }

    /// <summary>Викликається в кінці конструктора нащадка — розраховує розміри вікна.</summary>
    protected void FinishLayout()
    {
        _fields.Height = _fields.GetPreferredSize(new Size(_fields.Width, 0)).Height;
        Height = HeaderH + _fields.Height + FooterH + 8;

        int by = Height - FooterH + 14;
        SaveButton.Location = new Point(Width - Pad - SaveButton.Width, by);
        foreach (Control c in Controls)
            if (c is RoundedButton { Tag: "cancel" } cancel)
                cancel.Location = new Point(SaveButton.Left - cancel.Width - 10, by);
        _error.SetBounds(Pad, by, Width - Pad * 2 - 290, 42);
    }

    protected void ShowError(string text)
    {
        _error.Text = text;
        System.Media.SystemSounds.Beep.Play();
    }

    private void TrySave()
    {
        _error.Text = "";
        try
        {
            var err = Save();
            if (err != null)
            {
                ShowError(err);
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    /// <summary>Перевіряє та зберігає дані. Повертає текст помилки або null.</summary>
    protected abstract string Save();

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter && e.Control) { TrySave(); e.Handled = true; }
        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        Theme.Hq(g);
        var ir = new RectangleF(Pad, 18, 40, 40);
        using (var ip = Theme.RoundRect(ir, 11))
        using (var ib = Theme.AccentBrush(ir))
            g.FillPath(ib, ip);
        Theme.DrawCentered(g, _glyph, Theme.Icon(14f), Color.White, ir);
        Theme.DrawLeft(g, _title, Theme.Semibold(14f), Theme.Text, new RectangleF(Pad + 54, 18, Width - 160, 40));
        using var p = new Pen(Theme.Alpha(Theme.Border, 140));
        g.DrawLine(p, Pad, Height - FooterH, Width - Pad, Height - FooterH);
    }
}
