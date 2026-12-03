using Dormitory.Data;
using Dormitory.Dialogs;
using Dormitory.Models;
using Dormitory.Services;
using Dormitory.UI;
using Dormitory.UI.Controls;

namespace Dormitory.Pages;

/// <summary>Облік студентів: пошук, фільтри, поселення, виселення.</summary>
public class StudentsPage : PageBase
{
    private readonly DataGridView _grid;
    private readonly ModernTextBox _search;
    private readonly ModernComboBox _faculty, _status, _course;
    private readonly Label _info;

    public StudentsPage() : base("Студенти", "Картотека студентів, поселення та виселення")
    {
        Action("Виселити", Icons.Evict, ButtonKind.Danger, Evict);
        Action("Поселити", Icons.SettleIn, ButtonKind.Success, Settle);
        Action("Видалити", Icons.Delete, ButtonKind.Secondary, Delete);
        Action("Змінити", Icons.Edit, ButtonKind.Secondary, Edit);
        Action("Додати", Icons.Add, ButtonKind.Primary, Add);

        _search = Filter(new ModernTextBox("Пошук: ПІБ, група, телефон...", Icons.Search), 320);
        _faculty = Filter(new ModernComboBox(), 190).Fill(
            new[] { new Choice<string>("Усі факультети", null) }.Concat(SeedData.Faculties.Select(f => new Choice<string>(f, f))));
        _course = Filter(new ModernComboBox(), 130).Fill(
            new[] { new Choice<int>("Усі курси", 0) }.Concat(Enumerable.Range(1, 6).Select(c => new Choice<int>($"{c} курс", c))));
        _status = Filter(new ModernComboBox(), 170).Fill(new[]
        {
            new Choice<string>("Усі статуси", null), new Choice<string>("Проживає", "Проживає"),
            new Choice<string>("Очікує", "Очікує"), new Choice<string>("Виселений", "Виселений"),
            new Choice<string>("Боржники", "debt")
        });
        _info = FilterInfo();

        _search.TextChanged += (_, _) => RefreshData();
        _faculty.SelectedIndexChanged += (_, _) => RefreshData();
        _course.SelectedIndexChanged += (_, _) => RefreshData();
        _status.SelectedIndexChanged += (_, _) => RefreshData();

        _grid = GridHelper.Create();
        _grid.Col("id", "№", 5);
        _grid.Col("name", "ПІБ", 28);
        _grid.Col("gender", "Стать", 7);
        _grid.Col("faculty", "Факультет", 14);
        _grid.Col("group", "Група", 9);
        _grid.Col("course", "Курс", 7);
        _grid.Col("room", "Кімната", 9);
        _grid.Col("checkin", "Заселено", 13, "dd.MM.yyyy");
        _grid.Col("balance", "Борг, ₴", 11, "#,0.00", true);
        _grid.Col("status", "Статус", 13);
        _grid.Badge("status", s => s switch { "Проживає" => Theme.Success, "Очікує" => Theme.Warning, _ => Theme.TextMuted });
        _grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && _grid.Columns[e.ColumnIndex].Name == "balance" && e.Value is decimal d)
                e.CellStyle.ForeColor = d > 0 ? Theme.Danger : d < 0 ? Theme.Success : Theme.TextMuted;
        };
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Edit(); };
        _grid.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Delete) Delete();
            if (e.KeyCode == Keys.Enter) { Edit(); e.Handled = true; }
        };

        var card = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(10, 6, 10, 10) };
        card.Controls.Add(_grid);
        Body.Controls.Add(card);
    }

    public override void RefreshData()
    {
        var keep = _grid.SelectedTag<Student>();
        var q = _search.Text.Trim().ToLower();
        var faculty = _faculty.Value<string>();
        var course = _course.Value<int>();
        var status = _status.Value<string>();

        var list = DataStore.Db.Students.Where(s =>
                (q.Length == 0 || s.FullName.ToLower().Contains(q) || s.Group.ToLower().Contains(q) || s.Phone.Contains(q) ||
                 DormService.RoomNumber(s.RoomId) == q) &&
                (faculty == null || s.Faculty == faculty) &&
                (course == 0 || s.Course == course) &&
                (status == null || (status == "debt" ? DormService.Balance(s) > 0 : DormService.StatusText(s) == status)))
            .OrderBy(s => s.LastName).ThenBy(s => s.FirstName).ToList();

        _grid.SuspendLayout();
        _grid.Rows.Clear();
        foreach (var s in list)
        {
            int i = _grid.Rows.Add(s.Id, s.FullName + (s.IsBenefit ? "  ★" : ""), s.Gender.Short(), s.Faculty, s.Group, s.Course,
                DormService.RoomNumber(s.RoomId), s.CheckInDate, DormService.Balance(s), DormService.StatusText(s));
            _grid.Rows[i].Tag = s;
            _grid.Rows[i].Cells["name"].ToolTipText = $"{s.Phone}  {s.Email}\n{(s.IsBenefit ? "Пільгова категорія" : "")}";
        }
        _grid.ResumeLayout();
        _grid.Reselect(keep);
        _info.Text = $"Знайдено: {list.Count}   ★ — пільговик";
    }

    private Student Current()
    {
        var s = _grid.SelectedTag<Student>();
        if (s == null) Warn("Оберіть студента у таблиці.");
        return s;
    }

    private void Add()
    {
        using var d = new StudentDialog(null);
        if (d.ShowDialog(FindForm()) != DialogResult.OK) return;
        RefreshData();
        NotifyChanged();
        Ok("Студента додано до бази");
    }

    private void Edit()
    {
        var s = Current();
        if (s == null) return;
        using var d = new StudentDialog(s);
        if (d.ShowDialog(FindForm()) != DialogResult.OK) return;
        RefreshData();
        Ok("Зміни збережено");
    }

    private void Delete()
    {
        var s = Current();
        if (s == null) return;
        if (s.RoomId != null)
        {
            MessageDialog.Error(FindForm(), "Неможливо видалити", "Студент проживає в гуртожитку. Спочатку виконайте виселення.");
            return;
        }
        var bal = DormService.Balance(s);
        var extra = bal > 0 ? $"\nУвага: у студента є заборгованість {Ua.Money(bal)}." : "";
        if (!MessageDialog.Confirm(FindForm(), "Видалення студента", $"Видалити картку «{s.FullName}» та всі його оплати?{extra}", "Видалити")) return;
        DormService.DeleteStudent(s);
        RefreshData();
        NotifyChanged();
        Ok("Картку студента видалено");
    }

    private void Settle()
    {
        var s = Current();
        if (s == null) return;
        using var d = new SettleDialog(s);
        if (d.ShowDialog(FindForm()) != DialogResult.OK) return;
        RefreshData();
        NotifyChanged();
        Ok($"{s.ShortName} — кімната {DormService.RoomNumber(s.RoomId)}");
    }

    private void Evict()
    {
        var s = Current();
        if (s == null) return;
        if (s.RoomId == null)
        {
            Warn("Студент не проживає в гуртожитку.");
            return;
        }
        if (!MessageDialog.Confirm(FindForm(), "Виселення", $"Виселити {s.FullName} з кімнати {DormService.RoomNumber(s.RoomId)} сьогоднішньою датою?", "Виселити")) return;
        DormService.Evict(s, DateTime.Today);
        var bal = DormService.Balance(s);
        RefreshData();
        NotifyChanged();
        if (bal > 0) Warn($"Виселено. Залишок боргу: {Ua.Money(bal)}");
        else Ok("Студента виселено");
    }
}
