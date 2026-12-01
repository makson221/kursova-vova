using Dormitory.Data;
using Dormitory.Models;
using Dormitory.Services;
using Dormitory.UI;
using Dormitory.UI.Controls;

namespace Dormitory.Pages;

/// <summary>Головна панель: ключові показники, діаграми, журнал подій, боржники.</summary>
public class DashboardPage : PageBase
{
    private readonly StatCard _living, _free, _debt, _requests;
    private readonly BarChart _chart;
    private readonly DonutChart _donut;
    private readonly FancyList _events, _debtors;

    public DashboardPage() : base("Головна панель", "Оперативна інформація про стан гуртожитку")
    {
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 3,
            BackColor = Theme.Background
        };
        for (int i = 0; i < 4; i++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 146));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 52));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 48));

        _living = new StatCard("Проживає студентів", Icons.People, Theme.Accent) { Dock = DockStyle.Fill };
        _free = new StatCard("Вільних місць", Icons.Rooms, Theme.Success) { Dock = DockStyle.Fill };
        _debt = new StatCard("Загальна заборгованість", Icons.Money, Theme.Danger) { Dock = DockStyle.Fill };
        _requests = new StatCard("Відкриті заявки", Icons.Repair, Theme.Warning) { Dock = DockStyle.Fill };
        var cards = new[] { _living, _free, _debt, _requests };
        for (int i = 0; i < 4; i++)
        {
            cards[i].Margin = new Padding(i == 0 ? 0 : 9, 0, i == 3 ? 0 : 9, 18);
            grid.Controls.Add(cards[i], i, 0);
        }

        var chartCard = new CardPanel("Заселеність по поверхах") { Dock = DockStyle.Fill, Glyph = Icons.Chart, Margin = new Padding(0, 0, 9, 18) };
        _chart = new BarChart { Dock = DockStyle.Fill };
        chartCard.Controls.Add(_chart);
        grid.Controls.Add(chartCard, 0, 1);
        grid.SetColumnSpan(chartCard, 3);

        var donutCard = new CardPanel("Заповненість") { Dock = DockStyle.Fill, Glyph = Icons.Building, Margin = new Padding(9, 0, 0, 18) };
        _donut = new DonutChart { Dock = DockStyle.Fill, Caption = "зайнято місць" };
        donutCard.Controls.Add(_donut);
        grid.Controls.Add(donutCard, 3, 1);

        var eventsCard = new CardPanel("Останні події") { Dock = DockStyle.Fill, Glyph = Icons.Clock, Margin = new Padding(0, 0, 9, 0) };
        _events = new FancyList { Dock = DockStyle.Fill };
        eventsCard.Controls.Add(_events);
        grid.Controls.Add(eventsCard, 0, 2);
        grid.SetColumnSpan(eventsCard, 2);

        var debtCard = new CardPanel("Найбільші боржники") { Dock = DockStyle.Fill, Glyph = Icons.Warning, Margin = new Padding(9, 0, 0, 0) };
        _debtors = new FancyList { Dock = DockStyle.Fill };
        debtCard.Controls.Add(_debtors);
        grid.Controls.Add(debtCard, 2, 2);
        grid.SetColumnSpan(debtCard, 2);

        Body.Controls.Add(grid);

        Action("Оновити", Icons.Refresh, ButtonKind.Secondary, RefreshData);
    }

    public override void RefreshData()
    {
        var db = DataStore.Db;
        _living.Value = DormService.Living.ToString();
        _living.Hint = $"із {db.Students.Count} студентів у базі";
        _free.Value = DormService.FreePlaces.ToString();
        _free.Hint = $"у {db.Rooms.Count(r => DormService.Free(r) > 0)} кімнатах з {db.Rooms.Count}";
        _debt.Value = Ua.Money(DormService.TotalDebt);
        _debt.Hint = $"боржників: {DormService.Debtors().Count()}";
        _requests.Value = DormService.OpenRequests.ToString();
        _requests.Hint = $"нових: {db.Requests.Count(r => r.Status == RequestStatus.New)}";

        _chart.SetData(db.Rooms.GroupBy(r => r.Floor).OrderBy(g => g.Key).Select(g =>
        {
            int cap = g.Sum(r => r.Capacity);
            int occ = g.Sum(DormService.Occupied);
            return new BarChart.Bar($"{g.Key} поверх", occ, cap, $"{(cap == 0 ? 0 : occ * 100 / cap)}%");
        }));

        _donut.Value = DormService.OccupancyRate;
        _donut.Legend1 = $"Зайнято: {DormService.Living}";
        _donut.Legend2 = $"Вільно: {DormService.FreePlaces}";

        _events.SetItems(db.Logs.Take(30).Select(l => new FancyList.Item(
            GlyphFor(l.Kind), ColorFor(l.Kind), l.Text, RelativeTime(l.Date))));

        _debtors.SetItems(DormService.Debtors().Take(15).Select(d => new FancyList.Item(
            Icons.Contact, Theme.Danger, d.Student.FullName,
            $"Кімната {DormService.RoomNumber(d.Student.RoomId)} · {d.Student.Group}",
            Ua.Money(d.Debt))));
    }

    private static string GlyphFor(string kind) => kind switch
    {
        "in" => Icons.SettleIn,
        "out" => Icons.Evict,
        "move" => Icons.Refresh,
        "pay" => Icons.Payment,
        "repair" => Icons.Repair,
        "add" => Icons.Add,
        "edit" => Icons.Edit,
        "warn" => Icons.Delete,
        "user" => Icons.Contact,
        _ => Icons.Info
    };

    private static Color ColorFor(string kind) => kind switch
    {
        "in" or "add" => Theme.Success,
        "out" or "warn" => Theme.Danger,
        "pay" => Theme.Accent2,
        "repair" => Theme.Warning,
        "move" or "edit" => Theme.Accent,
        _ => Theme.Info
    };

    private static string RelativeTime(DateTime d)
    {
        var span = DateTime.Now - d;
        if (span.TotalMinutes < 1) return "щойно";
        if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes} хв тому";
        if (span.TotalHours < 24) return $"{(int)span.TotalHours} год тому";
        if (span.TotalDays < 7) return $"{(int)span.TotalDays} дн. тому";
        return d.ToString("dd.MM.yyyy HH:mm");
    }
}
