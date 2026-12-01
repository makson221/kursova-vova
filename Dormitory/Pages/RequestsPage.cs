using Dormitory.Data;
using Dormitory.Dialogs;
using Dormitory.Models;
using Dormitory.Services;
using Dormitory.UI;
using Dormitory.UI.Controls;

namespace Dormitory.Pages;

/// <summary>Заявки на ремонт та обслуговування приміщень.</summary>
public class RequestsPage : PageBase
{
    private readonly DataGridView _grid;
    private readonly SegmentedControl _tabs;
    private readonly ModernTextBox _search;
    private readonly Label _info;

    public RequestsPage() : base("Заявки на ремонт", "Облік несправностей та контроль їх усунення")
    {
        Action("Видалити", Icons.Delete, ButtonKind.Secondary, Delete);
        Action("Виконано", Icons.Check, ButtonKind.Success, () => SetStatus(RequestStatus.Done));
        Action("В роботу", Icons.Play, ButtonKind.Secondary, () => SetStatus(RequestStatus.InProgress));
        Action("Нова заявка", Icons.Add, ButtonKind.Primary, Add);

        _tabs = Filter(new SegmentedControl("Активні", "Нові", "В роботі", "Виконані", "Усі"), 470);
        _tabs.Height = 42;
        _search = Filter(new ModernTextBox("Пошук за темою або кімнатою...", Icons.Search), 280);
        _info = FilterInfo();
        _tabs.SelectedIndexChanged += (_, _) => RefreshData();
        _search.TextChanged += (_, _) => RefreshData();

        _grid = GridHelper.Create();
        _grid.Col("id", "№", 6);
        _grid.Col("created", "Створено", 13, "dd.MM.yyyy HH:mm");
        _grid.Col("room", "Місце", 10);
        _grid.Col("title", "Тема", 30);
        _grid.Col("priority", "Пріоритет", 13);
        _grid.Col("status", "Статус", 13);
        _grid.Col("closed", "Закрито", 11, "dd.MM.yyyy");
        _grid.Badge("priority", p => p switch { "Високий" => Theme.Danger, "Звичайний" => Theme.Info, _ => Theme.TextMuted });
        _grid.Badge("status", s => s switch { "Нова" => Theme.Warning, "В роботі" => Theme.Accent, _ => Theme.Success });
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Edit(); };

        var card = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(10, 6, 10, 10) };
        card.Controls.Add(_grid);
        Body.Controls.Add(card);
    }

    public override void RefreshData()
    {
        var keep = _grid.SelectedTag<RepairRequest>();
        var q = _search.Text.Trim().ToLower();
        var list = DataStore.Db.Requests.Where(r => _tabs.SelectedIndex switch
            {
                0 => r.Status != RequestStatus.Done,
                1 => r.Status == RequestStatus.New,
                2 => r.Status == RequestStatus.InProgress,
                3 => r.Status == RequestStatus.Done,
                _ => true
            })
            .Where(r => q.Length == 0 || r.Title.ToLower().Contains(q) || DormService.RoomNumber(r.RoomId).Contains(q))
            .OrderByDescending(r => r.Priority).ThenByDescending(r => r.CreatedAt).ToList();

        _grid.Rows.Clear();
        foreach (var r in list)
        {
            int i = _grid.Rows.Add(r.Id, r.CreatedAt, r.RoomId == null ? "Загальне" : DormService.RoomNumber(r.RoomId), r.Title,
                r.Priority.Text(), r.Status.Text(), r.ClosedAt);
            _grid.Rows[i].Tag = r;
            _grid.Rows[i].Cells["title"].ToolTipText = r.Description;
        }
        _grid.Reselect(keep);
        _info.Text = $"Показано: {list.Count}";
    }

    private void Add()
    {
        using var d = new RequestDialog(null);
        if (d.ShowDialog(FindForm()) != DialogResult.OK) return;
        RefreshData();
        NotifyChanged();
        Ok("Заявку зареєстровано");
    }

    private void Edit()
    {
        var r = _grid.SelectedTag<RepairRequest>();
        if (r == null) { Warn("Оберіть заявку."); return; }
        using var d = new RequestDialog(r);
        if (d.ShowDialog(FindForm()) != DialogResult.OK) return;
        RefreshData();
        NotifyChanged();
        Ok("Заявку оновлено");
    }

    private void SetStatus(RequestStatus status)
    {
        var r = _grid.SelectedTag<RepairRequest>();
        if (r == null) { Warn("Оберіть заявку."); return; }
        if (r.Status == status) { Warn($"Заявка вже має статус «{status.Text()}»."); return; }
        r.Status = status;
        r.ClosedAt = status == RequestStatus.Done ? DateTime.Now : null;
        DataStore.Log($"Заявка №{r.Id} «{r.Title}»: {status.Text()}", "repair");
        DataStore.Save();
        RefreshData();
        NotifyChanged();
        Ok($"Статус змінено: {status.Text()}");
    }

    private void Delete()
    {
        var r = _grid.SelectedTag<RepairRequest>();
        if (r == null) { Warn("Оберіть заявку."); return; }
        if (!MessageDialog.Confirm(FindForm(), "Видалення заявки", $"Видалити заявку №{r.Id} «{r.Title}»?", "Видалити")) return;
        DataStore.Db.Requests.Remove(r);
        DataStore.Log($"Видалено заявку №{r.Id}", "warn");
        DataStore.Save();
        RefreshData();
        NotifyChanged();
        Ok("Заявку видалено");
    }
}
