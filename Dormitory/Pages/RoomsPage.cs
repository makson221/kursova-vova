using Dormitory.Data;
using Dormitory.Dialogs;
using Dormitory.Models;
using Dormitory.Services;
using Dormitory.UI;
using Dormitory.UI.Controls;

namespace Dormitory.Pages;

/// <summary>Житловий фонд: кімнати та їх мешканці.</summary>
public class RoomsPage : PageBase
{
    private readonly DataGridView _grid;
    private readonly ModernTextBox _search;
    private readonly ModernComboBox _floor, _state, _gender;
    private readonly CardPanel _details;
    private readonly FancyList _residents;
    private readonly Label _summary, _info;

    public RoomsPage() : base("Кімнати", "Житловий фонд гуртожитку та заселеність")
    {
        Action("Видалити", Icons.Delete, ButtonKind.Danger, Delete);
        Action("Змінити", Icons.Edit, ButtonKind.Secondary, Edit);
        Action("Додати кімнату", Icons.Add, ButtonKind.Primary, Add);

        _search = Filter(new ModernTextBox("Номер кімнати...", Icons.Search), 220);
        _floor = Filter(new ModernComboBox(), 150);
        _gender = Filter(new ModernComboBox(), 160).Fill(new[]
        {
            new Choice<Gender?>("Усі типи", null), new Choice<Gender?>("Чоловічі", Gender.Male), new Choice<Gender?>("Жіночі", Gender.Female)
        });
        _state = Filter(new ModernComboBox(), 170).Fill(new[]
        {
            new Choice<string>("Будь-який стан", null), new Choice<string>("Вільна", "Вільна"),
            new Choice<string>("Частково", "Частково"), new Choice<string>("Заповнена", "Заповнена"),
            new Choice<string>("Є вільні місця", "free")
        });
        _info = FilterInfo();
        FillFloors();

        _search.TextChanged += (_, _) => RefreshData();
        _floor.SelectedIndexChanged += (_, _) => RefreshData();
        _gender.SelectedIndexChanged += (_, _) => RefreshData();
        _state.SelectedIndexChanged += (_, _) => RefreshData();

        _grid = GridHelper.Create();
        _grid.Col("number", "№", 7);
        _grid.Col("floor", "Пов.", 6);
        _grid.Col("gender", "Тип", 7);
        _grid.Col("category", "Категорія", 12);
        _grid.Col("occupancy", "Заселеність", 19);
        _grid.Col("area", "м²", 6, "0.#", true);
        _grid.Col("price", "Ціна, ₴", 9, "#,0", true);
        _grid.Col("state", "Стан", 15);
        _grid.Progress("occupancy");
        _grid.Badge("state", s => s switch { "Вільна" => Theme.Success, "Частково" => Theme.Warning, _ => Theme.Danger });
        _grid.SelectionChanged += (_, _) => ShowDetails();
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Edit(); };

        var gridCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(10, 6, 10, 10) };
        gridCard.Controls.Add(_grid);

        _details = new CardPanel("Мешканці") { Dock = DockStyle.Right, Width = 300, Glyph = Icons.People };
        _residents = new FancyList { Dock = DockStyle.Fill };
        _summary = new Label { Dock = DockStyle.Top, Height = 64, ForeColor = Theme.TextMuted, Font = Theme.Font(9.5f), BackColor = Theme.Surface };
        _details.Controls.Add(_residents);
        _details.Controls.Add(_summary);

        var spacer = new Panel { Dock = DockStyle.Right, Width = 18, BackColor = Theme.Background };
        Body.Controls.Add(gridCard);
        Body.Controls.Add(spacer);
        Body.Controls.Add(_details);
    }

    private void FillFloors()
    {
        var current = _floor.Items.Count > 0 ? _floor.Value<int>() : 0;
        _floor.Fill(new[] { new Choice<int>("Усі поверхи", 0) }
            .Concat(DataStore.Db.Rooms.Select(r => r.Floor).Distinct().OrderBy(f => f).Select(f => new Choice<int>($"{f} поверх", f))), current);
    }

    public override void RefreshData()
    {
        var keep = _grid.SelectedTag<Room>();
        var q = _search.Text.Trim().ToLower();
        int floor = _floor.Value<int>();
        var gender = _gender.Value<Gender?>();
        var state = _state.Value<string>();

        var list = DataStore.Db.Rooms.Where(r =>
                (q.Length == 0 || r.Number.ToLower().Contains(q)) &&
                (floor == 0 || r.Floor == floor) &&
                (gender == null || r.Gender == gender) &&
                (state == null || (state == "free" ? DormService.Free(r) > 0 : DormService.RoomStatus(r) == state)))
            .OrderBy(r => r.Floor).ThenBy(r => r.Number).ToList();

        _grid.Rows.Clear();
        foreach (var r in list)
        {
            int i = _grid.Rows.Add(r.Number, r.Floor, r.Gender == Gender.Male ? "Чол." : "Жін.", r.Category.Text(),
                $"{DormService.Occupied(r)}/{r.Capacity}", r.Area, r.Price, DormService.RoomStatus(r));
            _grid.Rows[i].Tag = r;
        }
        _grid.Reselect(keep);
        _info.Text = $"Кімнат: {list.Count} · місць: {list.Sum(r => r.Capacity)} · вільно: {list.Sum(DormService.Free)}";
        ShowDetails();
    }

    private void ShowDetails()
    {
        var r = _grid.SelectedTag<Room>();
        if (r == null)
        {
            _details.Title = "Мешканці";
            _summary.Text = "Оберіть кімнату в таблиці.";
            _residents.SetItems(Array.Empty<FancyList.Item>());
            return;
        }
        _details.Title = $"Кімната {r.Number}";
        _summary.Text = $"{r.Gender.Text()} · {r.Category.Text()} · {r.Area:0.#} м²\nВільно місць: {DormService.Free(r)} з {r.Capacity}" +
                        (string.IsNullOrEmpty(r.Note) ? "" : $"\n{r.Note}");
        var residents = DormService.Residents(r).Select(s =>
        {
            var bal = DormService.Balance(s);
            return new FancyList.Item(Icons.Contact, bal > 0 ? Theme.Danger : Theme.Success, s.FullName,
                $"{s.Group} · з {s.CheckInDate:dd.MM.yyyy}", bal > 0 ? Ua.Money(bal) : "✓");
        }).ToList();
        for (int i = residents.Count; i < r.Capacity; i++)
            residents.Add(new FancyList.Item(Icons.Add, Theme.TextMuted, "Вільне місце", "Можна поселити студента"));
        _residents.SetItems(residents);
    }

    private void Add()
    {
        using var d = new RoomDialog(null);
        if (d.ShowDialog(FindForm()) != DialogResult.OK) return;
        FillFloors();
        RefreshData();
        NotifyChanged();
        Ok("Кімнату додано");
    }

    private void Edit()
    {
        var r = _grid.SelectedTag<Room>();
        if (r == null) { Warn("Оберіть кімнату."); return; }
        using var d = new RoomDialog(r);
        if (d.ShowDialog(FindForm()) != DialogResult.OK) return;
        FillFloors();
        RefreshData();
        Ok("Зміни збережено");
    }

    private void Delete()
    {
        var r = _grid.SelectedTag<Room>();
        if (r == null) { Warn("Оберіть кімнату."); return; }
        var err = DormService.CheckDeleteRoom(r);
        if (err != null)
        {
            MessageDialog.Error(FindForm(), "Неможливо видалити", err);
            return;
        }
        if (!MessageDialog.Confirm(FindForm(), "Видалення кімнати", $"Видалити кімнату {r.Number}?", "Видалити")) return;
        DormService.DeleteRoom(r);
        FillFloors();
        RefreshData();
        NotifyChanged();
        Ok("Кімнату видалено");
    }
}
