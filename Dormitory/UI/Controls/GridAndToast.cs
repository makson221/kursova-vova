namespace Dormitory.UI.Controls;

/// <summary>Налаштування DataGridView у стилі теми + кастомні клітинки (бейджі, прогрес).</summary>
public static class GridHelper
{
    public static DataGridView Create()
    {
        var g = new DataGridView { Dock = DockStyle.Fill };
        Style(g);
        return g;
    }

    public static void Style(DataGridView g)
    {
        Theme.DoubleBuffer(g);
        g.BorderStyle = BorderStyle.None;
        g.BackgroundColor = Theme.Surface;
        g.GridColor = Theme.Alpha(Theme.Border, 255);
        g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        g.EnableHeadersVisualStyles = false;
        g.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Theme.Surface,
            ForeColor = Theme.TextMuted,
            SelectionBackColor = Theme.Surface,
            SelectionForeColor = Theme.TextMuted,
            Font = Theme.Semibold(9.5f),
            Padding = new Padding(10, 0, 0, 0),
            Alignment = DataGridViewContentAlignment.MiddleLeft
        };
        g.ColumnHeadersHeight = 46;
        g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        g.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Theme.Surface,
            ForeColor = Theme.Text,
            SelectionBackColor = Theme.Blend(Theme.Surface, Theme.Accent, 0.32f),
            SelectionForeColor = Color.White,
            Font = Theme.Font(10f),
            Padding = new Padding(10, 0, 4, 0)
        };
        g.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Theme.Blend(Theme.Surface, Theme.SurfaceAlt, 0.35f) };
        g.RowTemplate.Height = 42;
        g.RowHeadersVisible = false;
        g.AllowUserToAddRows = false;
        g.AllowUserToDeleteRows = false;
        g.AllowUserToResizeRows = false;
        g.AllowUserToOrderColumns = false;
        g.ReadOnly = true;
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        g.MultiSelect = false;
        g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        g.ScrollBars = ScrollBars.Vertical;
        g.ShowCellToolTips = true;
    }

    public static DataGridViewColumn Col(this DataGridView g, string name, string header, float weight,
        string format = null, bool right = false)
    {
        var c = new DataGridViewTextBoxColumn
        {
            Name = name,
            HeaderText = header,
            FillWeight = weight,
            SortMode = DataGridViewColumnSortMode.Automatic
        };
        if (format != null) c.DefaultCellStyle.Format = format;
        if (right)
        {
            c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            c.DefaultCellStyle.Padding = new Padding(4, 0, 14, 0);
            c.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            c.HeaderCell.Style.Padding = new Padding(0, 0, 14, 0);
        }
        g.Columns.Add(c);
        return c;
    }

    /// <summary>Колонка-«бейдж»: текст малюється в кольоровій пігулці.</summary>
    public static void Badge(this DataGridView g, string column, Func<string, Color> color)
    {
        g.CellPainting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || g.Columns[e.ColumnIndex].Name != column) return;
            e.PaintBackground(e.CellBounds, true);
            var text = e.FormattedValue?.ToString() ?? "";
            if (text.Length > 0)
            {
                var gr = e.Graphics;
                Theme.Hq(gr);
                var c = color(text);
                var font = Theme.Semibold(8.8f);
                var size = gr.MeasureString(text, font);
                var r = new RectangleF(e.CellBounds.X + 10, e.CellBounds.Y + (e.CellBounds.Height - 24) / 2f, size.Width + 18, 24);
                using var path = Theme.RoundRect(r, 12);
                using var b = new SolidBrush(Theme.Alpha(c, 48));
                gr.FillPath(b, path);
                using var dot = new SolidBrush(c);
                gr.FillEllipse(dot, r.X + 8, r.Y + 9, 6, 6);
                Theme.DrawLeft(gr, text, font, Theme.Blend(c, Color.White, 0.25f), new RectangleF(r.X + 16, r.Y, r.Width - 14, r.Height));
            }
            e.Handled = true;
        };
    }

    /// <summary>Колонка-прогрес: значення у форматі «зайнято/всього».</summary>
    public static void Progress(this DataGridView g, string column)
    {
        g.CellPainting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || g.Columns[e.ColumnIndex].Name != column) return;
            e.PaintBackground(e.CellBounds, true);
            var text = e.FormattedValue?.ToString() ?? "";
            var parts = text.Split('/');
            if (parts.Length == 2 && int.TryParse(parts[0], out var a) && int.TryParse(parts[1], out var b) && b > 0)
            {
                var gr = e.Graphics;
                Theme.Hq(gr);
                float ratio = Math.Clamp((float)a / b, 0, 1);
                var cb = e.CellBounds;
                float barW = Math.Max(30, cb.Width - 70);
                var track = new RectangleF(cb.X + 10, cb.Y + cb.Height / 2f - 4, barW, 8);
                using (var tp = Theme.RoundRect(track, 4))
                using (var tb = new SolidBrush(Theme.Border))
                    gr.FillPath(tb, tp);
                if (ratio > 0)
                {
                    var fill = new RectangleF(track.X, track.Y, Math.Max(8, track.Width * ratio), track.Height);
                    var col = ratio >= 1 ? Theme.Danger : ratio >= 0.5f ? Theme.Warning : Theme.Success;
                    using var fp = Theme.RoundRect(fill, 4);
                    using var fb = new SolidBrush(col);
                    gr.FillPath(fb, fp);
                }
                Theme.DrawLeft(gr, $"{a} / {b}", Theme.Font(9f), Theme.Text, new RectangleF(track.Right + 8, cb.Y, 60, cb.Height));
            }
            e.Handled = true;
        };
    }

    public static T SelectedTag<T>(this DataGridView g) where T : class => g.CurrentRow?.Tag as T;

    /// <summary>Повторно виділяє рядок з тим самим об'єктом після оновлення.</summary>
    public static void Reselect(this DataGridView g, object tag)
    {
        if (tag == null) return;
        foreach (DataGridViewRow r in g.Rows)
        {
            if (!Equals(r.Tag, tag)) continue;
            r.Selected = true;
            g.CurrentCell = r.Cells[0];
            break;
        }
    }
}

/// <summary>Спливаюче повідомлення в правому нижньому куті вікна.</summary>
public static class Toast
{
    public static void Show(Control anyControl, string text, Color? color = null, string glyph = null)
    {
        var form = anyControl as Form ?? anyControl?.FindForm();
        if (form == null) return;
        var t = new ToastPanel(text, color ?? Theme.Success, glyph ?? Icons.Check);
        form.Controls.Add(t);
        t.Location = new Point(form.ClientSize.Width - t.Width - 28, form.ClientSize.Height - t.Height - 28);
        t.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        t.BringToFront();
        var timer = new System.Windows.Forms.Timer { Interval = 2800 };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            timer.Dispose();
            form.Controls.Remove(t);
            t.Dispose();
        };
        timer.Start();
    }

    private class ToastPanel : Control
    {
        private readonly Color _color;
        private readonly string _glyph;

        public ToastPanel(string text, Color color, string glyph)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Text = text;
            _color = color;
            _glyph = glyph;
            Font = Theme.Font(10f);
            var size = TextRenderer.MeasureText(text, Font);
            Size = new Size(Math.Min(520, size.Width + 84), 56);
            Cursor = Cursors.Hand;
            Click += (_, _) => Visible = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? Theme.Background);
            Theme.Hq(g);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using var path = Theme.RoundRect(r, 12);
            using (var b = new SolidBrush(Theme.SurfaceAlt)) g.FillPath(b, path);
            using (var p = new Pen(Theme.Alpha(_color, 180))) g.DrawPath(p, path);
            var ir = new RectangleF(12, 12, 32, 32);
            using (var ib = new SolidBrush(Theme.Alpha(_color, 60))) g.FillEllipse(ib, ir);
            Theme.DrawCentered(g, _glyph, Theme.Icon(11f), _color, ir);
            Theme.DrawLeft(g, Text, Font, Theme.Text, new RectangleF(56, 0, Width - 64, Height));
        }
    }
}
