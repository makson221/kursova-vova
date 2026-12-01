using Dormitory.Data;
using Dormitory.Dialogs;
using Dormitory.Models;
using Dormitory.UI;
using Dormitory.UI.Controls;

namespace Dormitory.Pages;

/// <summary>Керування обліковими записами (лише для адміністратора).</summary>
public class UsersPage : PageBase
{
    private readonly User _me;
    private readonly DataGridView _grid;

    public UsersPage(User me) : base("Користувачі", "Облікові записи та ролі доступу")
    {
        _me = me;
        Action("Видалити", Icons.Delete, ButtonKind.Danger, Delete);
        Action("Змінити", Icons.Edit, ButtonKind.Secondary, Edit);
        Action("Додати", Icons.Add, ButtonKind.Primary, Add);

        _grid = GridHelper.Create();
        _grid.Col("id", "№", 6);
        _grid.Col("login", "Логін", 18);
        _grid.Col("name", "ПІБ", 40);
        _grid.Col("role", "Роль", 18);
        _grid.Badge("role", r => r == "Адміністратор" ? Theme.Pink : Theme.Accent2);
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Edit(); };

        var card = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(10, 6, 10, 10) };
        card.Controls.Add(_grid);
        Body.Controls.Add(card);
    }

    public override void RefreshData()
    {
        _grid.Rows.Clear();
        foreach (var u in DataStore.Db.Users.OrderBy(u => u.Id))
        {
            int i = _grid.Rows.Add(u.Id, u.Login, u.FullName + (u == _me ? "  (ви)" : ""), u.Role.Text());
            _grid.Rows[i].Tag = u;
        }
    }

    private void Add()
    {
        using var d = new UserDialog(null);
        if (d.ShowDialog(FindForm()) != DialogResult.OK) return;
        RefreshData();
        Ok("Користувача створено");
    }

    private void Edit()
    {
        var u = _grid.SelectedTag<User>();
        if (u == null) { Warn("Оберіть користувача."); return; }
        using var d = new UserDialog(u);
        if (d.ShowDialog(FindForm()) != DialogResult.OK) return;
        RefreshData();
        Ok("Дані користувача оновлено");
    }

    private void Delete()
    {
        var u = _grid.SelectedTag<User>();
        if (u == null) { Warn("Оберіть користувача."); return; }
        if (u == _me) { MessageDialog.Error(FindForm(), "Неможливо видалити", "Не можна видалити власний обліковий запис."); return; }
        if (!MessageDialog.Confirm(FindForm(), "Видалення користувача", $"Видалити обліковий запис «{u.Login}»?", "Видалити")) return;
        DataStore.Db.Users.Remove(u);
        DataStore.Log($"Видалено користувача {u.Login}", "warn");
        DataStore.Save();
        RefreshData();
        Ok("Користувача видалено");
    }
}
