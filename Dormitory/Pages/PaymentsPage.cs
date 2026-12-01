using Dormitory.Data;
using Dormitory.Dialogs;
using Dormitory.Models;
using Dormitory.Services;
using Dormitory.UI;
using Dormitory.UI.Controls;

namespace Dormitory.Pages;

/// <summary>Оплата проживання: журнал платежів та відомість боржників.</summary>
public class PaymentsPage : PageBase
{
    private readonly SegmentedControl _tabs;
    private readonly DataGridView _payments, _debts;
    private readonly ModernTextBox _search;
    private readonly ModernComboBox _month;
    private readonly Label _info;
    private readonly CardPanel _card;

    public PaymentsPage() : base("Оплата проживання", "Реєстрація платежів і контроль заборгованості")
    {
        Action("Видалити", Icons.Delete, ButtonKind.Danger, Delete);
        Action("Нова оплата", Icons.Add, ButtonKind.Primary, AddPayment);

        _tabs = Filter(new SegmentedControl("Платежі", "Боржники"), 260);
        _tabs.Height = 42;
        _search = Filter(new ModernTextBox("Пошук студента...", Icons.Search), 260);
        var months = Enumerable.Range(0, 12).Select(i => new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-i))
            .Select(d => new Choice<DateTime?>(Ua.MonthYear(d), d));
        _month = Filter(new ModernComboBox(), 190).Fill(new[] { new Choice<DateTime?>("За весь час", null) }.Concat(months));
        _info = FilterInfo();

        _tabs.SelectedIndexChanged += (_, _) => SwitchTab();
        _search.TextChanged += (_, _) => RefreshData();
        _month.SelectedIndexChanged += (_, _) => RefreshData();

        _payments = GridHelper.Create();
        _payments.Col("date", "Дата", 11, "dd.MM.yyyy");
        _payments.Col("student", "Студент", 30);
        _payments.Col("room", "Кімната", 9);
        _payments.Col("period", "Період", 14);
        _payments.Col("method", "Спосіб", 13);
        _payments.Col("amount", "Сума, ₴", 12, "#,0.00", true);
        _payments.Col("comment", "Коментар", 16);
        _payments.Badge("method", m => m switch { "Картка" => Theme.Accent, "Готівка" => Theme.Success, _ => Theme.Info });

        _debts = GridHelper.Create();
        _debts.Col("student", "Студент", 30);
        _debts.Col("room", "Кімната", 9);
        _debts.Col("group", "Група", 10);
        _debts.Col("fee", "Тариф, ₴", 11, "#,0.00", true);
        _debts.Col("accrued", "Нараховано, ₴", 13, "#,0.00", true);
        _debts.Col("paid", "Сплачено, ₴", 13, "#,0.00", true);
        _debts.Col("debt", "Борг, ₴", 12, "#,0.00", true);
        _debts.Col("months", "Міс. боргу", 9, "0.#", true);
        _debts.CellFormatting += (_, e) =>
        {
            if (e.RowIndex >= 0 && _debts.Columns[e.ColumnIndex].Name == "debt") { e.CellStyle.ForeColor = Theme.Danger; e.CellStyle.Font = Theme.Semibold(10f); }
        };
        _debts.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) AddPayment(); };

        _card = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(10, 6, 10, 10) };
        _card.Controls.Add(_payments);
        Body.Controls.Add(_card);
    }

    private void SwitchTab()
    {
        _card.Controls.Clear();
        _card.Controls.Add(_tabs.SelectedIndex == 0 ? _payments : _debts);
        _month.Visible = _tabs.SelectedIndex == 0;
        RefreshData();
    }

    public override void RefreshData()
    {
        var q = _search.Text.Trim().ToLower();
        var db = DataStore.Db;
        if (_tabs.SelectedIndex == 0)
        {
            var month = _month.Value<DateTime?>();
            var list = db.Payments
                .Select(p => (p, s: db.Students.FirstOrDefault(s => s.Id == p.StudentId)))
                .Where(x => x.s != null && (q.Length == 0 || x.s.FullName.ToLower().Contains(q)) &&
                            (month == null || (x.p.Date.Year == month.Value.Year && x.p.Date.Month == month.Value.Month)))
                .OrderByDescending(x => x.p.Date).ThenByDescending(x => x.p.Id).ToList();
            _payments.Rows.Clear();
            foreach (var (p, s) in list)
            {
                int i = _payments.Rows.Add(p.Date, s.FullName, DormService.RoomNumber(s.RoomId), Ua.MonthYear(p.Period), p.Method.Text(), p.Amount, p.Comment);
                _payments.Rows[i].Tag = p;
            }
            _info.Text = $"Платежів: {list.Count} · на суму {Ua.Money(list.Sum(x => x.p.Amount))}";
        }
        else
        {
            var list = DormService.Debtors().Where(d => q.Length == 0 || d.Student.FullName.ToLower().Contains(q)).ToList();
            _debts.Rows.Clear();
            foreach (var (s, debt) in list)
            {
                int i = _debts.Rows.Add(s.FullName, DormService.RoomNumber(s.RoomId), s.Group, s.MonthlyFee,
                    DormService.Accrued(s), DormService.Paid(s), debt, s.MonthlyFee > 0 ? Math.Round(debt / s.MonthlyFee, 1) : 0);
                _debts.Rows[i].Tag = s;
            }
            _info.Text = $"Боржників: {list.Count} · сума боргу {Ua.Money(list.Sum(d => d.Debt))}";
        }
    }

    private void AddPayment()
    {
        var pre = _tabs.SelectedIndex == 1 ? _debts.SelectedTag<Student>() : null;
        using var d = new PaymentDialog(pre);
        if (d.ShowDialog(FindForm()) != DialogResult.OK) return;
        RefreshData();
        NotifyChanged();
        Ok("Оплату зареєстровано");
    }

    private void Delete()
    {
        if (_tabs.SelectedIndex != 0) { Warn("Перейдіть на вкладку «Платежі»."); return; }
        var p = _payments.SelectedTag<Payment>();
        if (p == null) { Warn("Оберіть платіж."); return; }
        if (!MessageDialog.Confirm(FindForm(), "Сторнування платежу", $"Видалити платіж на суму {Ua.Money(p.Amount)} від {p.Date:dd.MM.yyyy}?", "Видалити")) return;
        DataStore.Db.Payments.Remove(p);
        DataStore.Log($"Видалено платіж {Ua.Money(p.Amount)}", "warn");
        DataStore.Save();
        RefreshData();
        NotifyChanged();
        Ok("Платіж видалено");
    }
}
