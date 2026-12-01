using System.Drawing.Printing;
using System.Text;
using Dormitory.Dialogs;
using Dormitory.Services;
using Dormitory.UI;
using Dormitory.UI.Controls;

namespace Dormitory.Pages;

/// <summary>Формування, перегляд, експорт і друк звітів.</summary>
public class ReportsPage : PageBase
{
    private readonly RichTextBox _preview;
    private readonly CardPanel _previewCard;
    private Report _report;
    private string _reportKey;
    private string[] _printLines = Array.Empty<string>();
    private int _printLine;

    public ReportsPage() : base("Звіти", "Аналітика та друковані відомості")
    {
        Action("Друк", Icons.Print, ButtonKind.Secondary, Print);
        Action("Зберегти TXT", Icons.Save, ButtonKind.Secondary, SaveTxt);
        Action("Експорт CSV", Icons.Export, ButtonKind.Primary, SaveCsv);

        var list = new CardPanel("Оберіть звіт") { Dock = DockStyle.Left, Width = 320, Glyph = Icons.Document, FillColor = Theme.Surface };
        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Theme.Surface, AutoScroll = true };
        foreach (var (key, title, desc) in ReportService.Catalog)
        {
            var tile = new ReportTile(title, desc) { Width = 284, Margin = new Padding(0, 0, 0, 8) };
            tile.Click += (_, _) => Generate(key, tile);
            flow.Controls.Add(tile);
        }
        list.Controls.Add(flow);

        _previewCard = new CardPanel("Попередній перегляд") { Dock = DockStyle.Fill, Glyph = Icons.Report };
        _preview = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = Theme.Surface,
            ForeColor = Theme.Text,
            Font = new Font("Consolas", 10f),
            WordWrap = false,
            Text = "Оберіть звіт у списку ліворуч."
        };
        _previewCard.Controls.Add(_preview);

        Body.Controls.Add(_previewCard);
        Body.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 18, BackColor = Theme.Background });
        Body.Controls.Add(list);
    }

    public override void RefreshData()
    {
        if (_reportKey == null) return;
        _report = ReportService.Build(_reportKey);
        _preview.Text = _report.ToText();
    }

    private void Generate(string key, ReportTile tile)
    {
        _reportKey = key;
        _report = ReportService.Build(key);
        _preview.Text = _report.ToText();
        _previewCard.Title = _report.Title;
        foreach (Control c in tile.Parent.Controls)
            if (c is ReportTile t) t.Selected = t == tile;
    }

    private bool Ensure()
    {
        if (_report != null) return true;
        Warn("Спочатку сформуйте звіт.");
        return false;
    }

    private void SaveCsv()
    {
        if (!Ensure()) return;
        using var d = new SaveFileDialog { Filter = "CSV (Excel)|*.csv", FileName = $"{_report.Title}.csv" };
        if (d.ShowDialog(FindForm()) != DialogResult.OK) return;
        WriteFile(d.FileName, _report.ToCsv());
    }

    private void SaveTxt()
    {
        if (!Ensure()) return;
        using var d = new SaveFileDialog { Filter = "Текстовий файл|*.txt", FileName = $"{_report.Title}.txt" };
        if (d.ShowDialog(FindForm()) != DialogResult.OK) return;
        WriteFile(d.FileName, _report.ToText());
    }

    private void WriteFile(string path, string text)
    {
        try
        {
            File.WriteAllText(path, text, new UTF8Encoding(true));
            Ok($"Збережено: {Path.GetFileName(path)}");
        }
        catch (Exception ex)
        {
            MessageDialog.Error(FindForm(), "Помилка збереження", ex.Message);
        }
    }

    private void Print()
    {
        if (!Ensure()) return;
        _printLines = _report.ToText().Replace("\r", "").Split('\n');
        _printLine = 0;
        using var doc = new PrintDocument { DocumentName = _report.Title };
        doc.BeginPrint += (_, _) => _printLine = 0;
        doc.PrintPage += (_, e) =>
        {
            using var font = new Font("Consolas", 8.5f);
            float lineH = font.GetHeight(e.Graphics!);
            float y = e.MarginBounds.Top;
            while (_printLine < _printLines.Length && y + lineH < e.MarginBounds.Bottom)
            {
                e.Graphics!.DrawString(_printLines[_printLine++], font, Brushes.Black, e.MarginBounds.Left, y);
                y += lineH;
            }
            e.HasMorePages = _printLine < _printLines.Length;
        };
        using var preview = new PrintPreviewDialog { Document = doc, Width = 1000, Height = 760, StartPosition = FormStartPosition.CenterParent };
        preview.ShowDialog(FindForm());
    }

    /// <summary>Плитка вибору звіту.</summary>
    private class ReportTile : Control
    {
        private bool _hover, _selected;
        private readonly string _desc;

        public bool Selected { get => _selected; set { _selected = value; Invalidate(); } }

        public ReportTile(string title, string desc)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Text = title;
            _desc = desc;
            Height = 66;
            Cursor = Cursors.Hand;
            BackColor = Theme.Surface;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            Theme.Hq(g);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using var path = Theme.RoundRect(r, 10);
            using (var b = new SolidBrush(_selected ? Theme.Blend(Theme.SurfaceAlt, Theme.Accent, 0.25f) : _hover ? Theme.SurfaceHover : Theme.SurfaceAlt))
                g.FillPath(b, path);
            if (_selected)
                using (var p = new Pen(Theme.Accent, 1.5f)) g.DrawPath(p, path);
            var ir = new RectangleF(12, 13, 40, 40);
            using (var ip = Theme.RoundRect(ir, 10))
            using (var ib = _selected ? (Brush)Theme.AccentBrush(ir) : new SolidBrush(Theme.Alpha(Theme.Accent, 50)))
                g.FillPath(ib, ip);
            Theme.DrawCentered(g, Icons.Document, Theme.Icon(13f), _selected ? Color.White : Theme.Accent2, ir);
            Theme.DrawLeft(g, Text, Theme.Semibold(10f), Theme.Text, new RectangleF(62, 12, Width - 70, 22));
            Theme.DrawLeft(g, _desc, Theme.Font(8.5f), Theme.TextMuted, new RectangleF(62, 34, Width - 70, 20));
        }
    }
}
