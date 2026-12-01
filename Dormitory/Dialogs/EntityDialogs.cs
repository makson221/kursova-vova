using System.Text.RegularExpressions;
using Dormitory.Data;
using Dormitory.Models;
using Dormitory.Services;
using Dormitory.UI;
using Dormitory.UI.Controls;

namespace Dormitory.Dialogs;

/// <summary>Елемент випадаючого списку «текст → значення».</summary>
public record Choice<T>(string Text, T Value)
{
    public override string ToString() => Text;
}

public static class ComboExt
{
    public static ModernComboBox Fill<T>(this ModernComboBox cb, IEnumerable<Choice<T>> items, T selected = default)
    {
        cb.Items.Clear();
        foreach (var i in items) cb.Items.Add(i);
        cb.SelectedIndex = 0;
        for (int i = 0; i < cb.Items.Count; i++)
            if (Equals(((Choice<T>)cb.Items[i]).Value, selected)) cb.SelectedIndex = i;
        return cb;
    }

    public static T Value<T>(this ModernComboBox cb) => cb.SelectedItem is Choice<T> c ? c.Value : default;

    public static IEnumerable<Choice<TEnum>> EnumChoices<TEnum>(Func<TEnum, string> text) where TEnum : struct, Enum =>
        Enum.GetValues<TEnum>().Select(v => new Choice<TEnum>(text(v), v));
}

/// <summary>Додавання / редагування студента.</summary>
public class StudentDialog : EditDialog
{
    private readonly Student _s;
    private readonly ModernTextBox _last, _first, _middle, _group, _phone, _email, _note;
    private readonly ModernComboBox _gender, _faculty, _course;
    private readonly DateBox _birth;
    private readonly ToggleSwitch _benefit;

    public StudentDialog(Student s) : base(s == null ? "Новий студент" : "Редагування студента", Icons.Contact, 640)
    {
        _s = s;
        _last = Field("Прізвище *", new ModernTextBox("Шевченко"));
        _first = Field("Ім'я *", new ModernTextBox("Тарас"));
        _middle = Field("По батькові", new ModernTextBox("Григорович"));
        _gender = Field("Стать *", new ModernComboBox()).Fill(ComboExt.EnumChoices<Gender>(g => g == Gender.Male ? "Чоловіча" : "Жіноча"), s?.Gender ?? Gender.Male);
        _birth = Field("Дата народження", new DateBox());
        _faculty = Field("Факультет *", new ModernComboBox()).Fill(SeedData.Faculties.Select(f => new Choice<string>(f, f)), s?.Faculty);
        _group = Field("Група *", new ModernTextBox("КН-31"));
        _course = Field("Курс *", new ModernComboBox()).Fill(Enumerable.Range(1, 6).Select(c => new Choice<int>($"{c} курс", c)), s?.Course ?? 1);
        _phone = Field("Телефон", new ModernTextBox("+380XXXXXXXXX"));
        _email = Field("E-mail", new ModernTextBox("name@univ.edu.ua"));
        _benefit = Field("Пільгова категорія", new ToggleSwitch("Пільга (знижка 50%)"), true, 30);
        _note = Field("Примітка", new ModernTextBox("Додаткова інформація..."), true);

        if (s != null)
        {
            _last.Text = s.LastName; _first.Text = s.FirstName; _middle.Text = s.MiddleName;
            _birth.Value = s.BirthDate == default ? null : s.BirthDate;
            _group.Text = s.Group; _phone.Text = s.Phone; _email.Text = s.Email;
            _benefit.Checked = s.IsBenefit; _note.Text = s.Note;
            if (s.RoomId != null) _gender.Enabled = false; // стать не змінюється для мешканця
        }
        else
        {
            _birth.Value = new DateTime(DateTime.Today.Year - 18, 1, 1);
        }
        FinishLayout();
    }

    protected override string Save()
    {
        string last = _last.Text.Trim(), first = _first.Text.Trim();
        if (last.Length < 2) return "Вкажіть прізвище (мінімум 2 символи).";
        if (first.Length < 2) return "Вкажіть ім'я.";
        if (!Regex.IsMatch(last + first + _middle.Text, @"^[\p{L}'’\- ]*$")) return "ПІБ може містити лише літери, апостроф та дефіс.";
        if (string.IsNullOrWhiteSpace(_group.Text)) return "Вкажіть групу.";
        var birth = _birth.Value;
        if (birth == null) return "Невірний формат дати народження (дд.мм.рррр).";
        int age = DateTime.Today.Year - birth.Value.Year;
        if (age < 14 || age > 70) return "Перевірте дату народження.";
        var phone = _phone.Text.Trim().Replace(" ", "").Replace("-", "");
        if (phone.Length > 0 && !Regex.IsMatch(phone, @"^\+?\d{10,12}$")) return "Телефон: 10–12 цифр, наприклад +380501234567.";
        if (_email.Text.Trim().Length > 0 && !Regex.IsMatch(_email.Text.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$")) return "Невірний формат e-mail.";

        var db = DataStore.Db;
        bool isNew = _s == null;
        var s = _s ?? new Student { Id = DataStore.NextId(db.Students, x => x.Id) };
        if (db.Students.Any(x => x != s && x.LastName == last && x.FirstName == first && x.MiddleName == _middle.Text.Trim() && x.BirthDate == birth))
            return "Такий студент уже є в базі.";

        s.LastName = last;
        s.FirstName = first;
        s.MiddleName = _middle.Text.Trim();
        s.Gender = _gender.Value<Gender>();
        s.BirthDate = birth.Value;
        s.Faculty = _faculty.Value<string>();
        s.Group = _group.Text.Trim().ToUpper();
        s.Course = _course.Value<int>();
        s.Phone = phone;
        s.Email = _email.Text.Trim();
        bool benefitChanged = s.IsBenefit != _benefit.Checked;
        s.IsBenefit = _benefit.Checked;
        s.Note = _note.Text.Trim();
        if (benefitChanged && DormService.RoomOf(s) is { } room) s.MonthlyFee = DormService.FeeFor(room, s);

        if (isNew)
        {
            db.Students.Add(s);
            DataStore.Log($"Додано студента {s.ShortName}", "add");
        }
        else DataStore.Log($"Оновлено дані студента {s.ShortName}", "edit");
        DataStore.Save();
        return null;
    }
}

/// <summary>Додавання / редагування кімнати.</summary>
public class RoomDialog : EditDialog
{
    private readonly Room _r;
    private readonly ModernTextBox _number, _note;
    private readonly NumberBox _floor, _capacity, _price, _area;
    private readonly ModernComboBox _gender, _category;

    public RoomDialog(Room r) : base(r == null ? "Нова кімната" : $"Кімната {r.Number}", Icons.Rooms, 600)
    {
        _r = r;
        _number = Field("Номер кімнати *", new ModernTextBox("101"));
        _floor = Field("Поверх *", new NumberBox("1"));
        _capacity = Field("Кількість місць *", new NumberBox("3"));
        _area = Field("Площа, м²", new NumberBox("18", true));
        _gender = Field("Тип (стать)", new ModernComboBox()).Fill(ComboExt.EnumChoices<Gender>(g => g == Gender.Male ? "Чоловіча" : "Жіноча"), r?.Gender ?? Gender.Male);
        _category = Field("Категорія", new ModernComboBox()).Fill(ComboExt.EnumChoices<RoomCategory>(c => c.Text()), r?.Category ?? RoomCategory.Standard);
        _price = Field("Вартість за місяць, ₴ *", new NumberBox("1100", true), true);
        _note = Field("Примітка", new ModernTextBox("Наприклад: потрібен ремонт меблів"), true);

        if (r != null)
        {
            _number.Text = r.Number; _floor.Value = r.Floor; _capacity.Value = r.Capacity;
            _area.Value = (decimal)r.Area; _price.Value = r.Price; _note.Text = r.Note;
            if (DormService.Occupied(r) > 0)
            {
                _gender.Enabled = false;
                Note($"У кімнаті проживає {DormService.Occupied(r)} студ. — зміна ціни застосовується до нових поселень.", Theme.Warning);
            }
        }
        FinishLayout();
    }

    protected override string Save()
    {
        var number = _number.Text.Trim();
        if (number.Length == 0) return "Вкажіть номер кімнати.";
        if (!_floor.TryGetValue(out var floor) || floor < 1 || floor > 30) return "Поверх — число від 1 до 30.";
        if (!_capacity.TryGetValue(out var cap) || cap < 1 || cap > 12) return "Кількість місць — від 1 до 12.";
        if (!_price.TryGetValue(out var price) || price <= 0) return "Вкажіть коректну вартість проживання.";
        _area.TryGetValue(out var area);

        var db = DataStore.Db;
        if (db.Rooms.Any(x => x != _r && string.Equals(x.Number, number, StringComparison.OrdinalIgnoreCase)))
            return $"Кімната з номером {number} вже існує.";
        if (_r != null && cap < DormService.Occupied(_r))
            return $"Неможливо зменшити кількість місць: у кімнаті проживає {DormService.Occupied(_r)} осіб.";

        var r = _r ?? new Room { Id = DataStore.NextId(db.Rooms, x => x.Id) };
        r.Number = number;
        r.Floor = (int)floor;
        r.Capacity = (int)cap;
        r.Price = price;
        r.Area = (double)area;
        r.Gender = _gender.Value<Gender>();
        r.Category = _category.Value<RoomCategory>();
        r.Note = _note.Text.Trim();
        if (_r == null)
        {
            db.Rooms.Add(r);
            DataStore.Log($"Додано кімнату {r.Number}", "add");
        }
        else DataStore.Log($"Оновлено кімнату {r.Number}", "edit");
        DataStore.Save();
        return null;
    }
}

/// <summary>Поселення / переселення студента.</summary>
public class SettleDialog : EditDialog
{
    private readonly Student _s;
    private readonly ModernComboBox _room;
    private readonly DateBox _date;
    private readonly Label _info;

    public SettleDialog(Student s) : base(s.RoomId == null ? "Поселення студента" : "Переселення студента", Icons.SettleIn, 560)
    {
        _s = s;
        Note($"{s.FullName} · {s.Gender.Text()} · {s.Faculty}, {s.Group}", Theme.Text);
        var rooms = DormService.SuitableRooms(s)
            .Select(r => new Choice<Room>($"№ {r.Number} · {r.Floor} пов. · {r.Category.Text()} · вільно {DormService.Free(r)}/{r.Capacity} · {r.Price:0} ₴", r))
            .ToList();
        _room = Field("Кімната (лише відповідні за статтю з вільними місцями)", new ModernComboBox(), true);
        if (rooms.Count > 0) _room.Fill(rooms);
        _date = Field("Дата поселення", new DateBox());
        _info = Note("", Theme.Accent2);
        _room.SelectedIndexChanged += (_, _) => UpdateInfo();
        UpdateInfo();
        if (rooms.Count == 0)
        {
            _info.Text = "Немає вільних кімнат, що підходять студенту.";
            _info.ForeColor = Theme.Danger;
            SaveButton.Enabled = false;
        }
        SaveButton.Text = s.RoomId == null ? "Поселити" : "Переселити";
        SaveButton.Glyph = Icons.SettleIn;
        FinishLayout();
    }

    private void UpdateInfo()
    {
        var r = _room.Value<Room>();
        if (r == null) return;
        var fee = DormService.FeeFor(r, _s);
        _info.Text = $"Щомісячна плата: {Ua.Money(fee)}" + (_s.IsBenefit ? " (з урахуванням пільги 50%)" : "") +
                     $"\nСусіди: {string.Join(", ", DormService.Residents(r).Select(x => x.ShortName).DefaultIfEmpty("немає"))}";
    }

    protected override string Save()
    {
        var r = _room.Value<Room>();
        var date = _date.Value;
        if (date == null) return "Невірна дата.";
        if (date > DateTime.Today.AddMonths(1)) return "Дата поселення не може бути більш ніж через місяць.";
        if (_s.CheckInDate != null && date < _s.CheckInDate) return "Дата переселення раніша за дату поточного поселення.";
        var err = DormService.CheckSettle(_s, r);
        if (err != null) return err;
        DormService.Settle(_s, r, date.Value);
        return null;
    }
}

/// <summary>Реєстрація оплати.</summary>
public class PaymentDialog : EditDialog
{
    private readonly ModernComboBox _student, _method, _period;
    private readonly NumberBox _amount;
    private readonly DateBox _date;
    private readonly ModernTextBox _comment;
    private readonly Label _info;

    public PaymentDialog(Student preselect = null) : base("Реєстрація оплати", Icons.Payment, 600)
    {
        var students = DataStore.Db.Students
            .Where(s => s.RoomId != null || DormService.Balance(s) != 0)
            .OrderBy(s => s.LastName).ThenBy(s => s.FirstName)
            .Select(s => new Choice<Student>($"{s.FullName} (к. {DormService.RoomNumber(s.RoomId)})", s));
        _student = Field("Студент *", new ModernComboBox(), true).Fill(students, preselect);
        _info = Note("");
        _amount = Field("Сума, ₴ *", new NumberBox("0.00", true));
        _date = Field("Дата оплати", new DateBox());
        var months = Enumerable.Range(-9, 13).Select(i => new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(i))
            .Select(d => new Choice<DateTime>(Ua.MonthYear(d), d)).ToList();
        _period = Field("За період", new ModernComboBox()).Fill(months, new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1));
        _method = Field("Спосіб оплати", new ModernComboBox()).Fill(ComboExt.EnumChoices<PaymentMethod>(m => m.Text()));
        _comment = Field("Коментар", new ModernTextBox("№ квитанції тощо"), true);
        _student.SelectedIndexChanged += (_, _) => UpdateInfo();
        UpdateInfo();
        SaveButton.Text = "Провести";
        FinishLayout();
    }

    private void UpdateInfo()
    {
        var s = _student.Value<Student>();
        if (s == null) return;
        var bal = DormService.Balance(s);
        _info.Text = $"Тариф: {Ua.Money(s.MonthlyFee)}/міс · " + (bal > 0 ? $"Заборгованість: {Ua.Money(bal)}" : $"Переплата: {Ua.Money(-bal)}");
        _info.ForeColor = bal > 0 ? Theme.Warning : Theme.Success;
        _amount.Value = bal > 0 ? Math.Min(bal, Math.Max(s.MonthlyFee, 1)) : s.MonthlyFee;
    }

    protected override string Save()
    {
        var s = _student.Value<Student>();
        if (s == null) return "Оберіть студента.";
        if (!_amount.TryGetValue(out var amount) || amount <= 0) return "Сума має бути більшою за нуль.";
        if (amount > 100000) return "Занадто велика сума.";
        var date = _date.Value;
        if (date == null) return "Невірна дата оплати.";
        if (date > DateTime.Today) return "Дата оплати не може бути в майбутньому.";

        var db = DataStore.Db;
        db.Payments.Add(new Payment
        {
            Id = DataStore.NextId(db.Payments, p => p.Id),
            StudentId = s.Id,
            Amount = Math.Round(amount, 2),
            Date = date.Value,
            Period = _period.Value<DateTime>(),
            Method = _method.Value<PaymentMethod>(),
            Comment = _comment.Text.Trim()
        });
        DataStore.Log($"Оплата {Ua.Money(amount)} від {s.ShortName}", "pay");
        DataStore.Save();
        return null;
    }
}

/// <summary>Заявка на ремонт.</summary>
public class RequestDialog : EditDialog
{
    private readonly RepairRequest _r;
    private readonly ModernTextBox _title, _desc;
    private readonly ModernComboBox _room, _priority, _status;

    public RequestDialog(RepairRequest r) : base(r == null ? "Нова заявка на ремонт" : $"Заявка №{r.Id}", Icons.Repair, 600)
    {
        _r = r;
        var rooms = new[] { new Choice<int?>("Загальне приміщення", null) }
            .Concat(DataStore.Db.Rooms.OrderBy(x => x.Number).Select(x => new Choice<int?>($"Кімната {x.Number}", x.Id)));
        _title = Field("Тема *", new ModernTextBox("Коротко: що сталося"), true);
        _room = Field("Місце", new ModernComboBox()).Fill(rooms, r?.RoomId);
        _priority = Field("Пріоритет", new ModernComboBox()).Fill(ComboExt.EnumChoices<Priority>(p => p.Text()), r?.Priority ?? Priority.Normal);
        _desc = Field("Опис", new ModernTextBox("Детальний опис проблеми") { Multiline = true }, true, 96);
        _status = Field("Статус", new ModernComboBox(), true).Fill(ComboExt.EnumChoices<RequestStatus>(s => s.Text()), r?.Status ?? RequestStatus.New);
        if (r != null)
        {
            _title.Text = r.Title;
            _desc.Text = r.Description;
        }
        FinishLayout();
    }

    protected override string Save()
    {
        if (_title.Text.Trim().Length < 3) return "Вкажіть тему заявки (мінімум 3 символи).";
        var db = DataStore.Db;
        var r = _r ?? new RepairRequest { Id = DataStore.NextId(db.Requests, x => x.Id), CreatedAt = DateTime.Now };
        r.Title = _title.Text.Trim();
        r.Description = _desc.Text.Trim();
        r.RoomId = _room.Value<int?>();
        r.Priority = _priority.Value<Priority>();
        var newStatus = _status.Value<RequestStatus>();
        if (newStatus == RequestStatus.Done && r.Status != RequestStatus.Done) r.ClosedAt = DateTime.Now;
        if (newStatus != RequestStatus.Done) r.ClosedAt = null;
        r.Status = newStatus;
        if (_r == null)
        {
            db.Requests.Add(r);
            DataStore.Log($"Нова заявка: {r.Title} ({DormService.RoomNumber(r.RoomId)})", "repair");
        }
        else DataStore.Log($"Оновлено заявку №{r.Id}: {r.Status.Text()}", "repair");
        DataStore.Save();
        return null;
    }
}

/// <summary>Користувач системи.</summary>
public class UserDialog : EditDialog
{
    private readonly User _u;
    private readonly ModernTextBox _login, _name, _pass, _pass2;
    private readonly ModernComboBox _role;

    public UserDialog(User u) : base(u == null ? "Новий користувач" : "Редагування користувача", Icons.Users, 560)
    {
        _u = u;
        _name = Field("ПІБ *", new ModernTextBox("Прізвище Ім'я По батькові"), true);
        _login = Field("Логін *", new ModernTextBox("login"));
        _role = Field("Роль", new ModernComboBox()).Fill(ComboExt.EnumChoices<UserRole>(r => r.Text()), u?.Role ?? UserRole.Commandant);
        _pass = Field(u == null ? "Пароль *" : "Новий пароль (порожньо — не змінювати)", new ModernTextBox("••••••") { Password = true });
        _pass2 = Field("Повтор пароля", new ModernTextBox("••••••") { Password = true });
        if (u != null)
        {
            _name.Text = u.FullName;
            _login.Text = u.Login;
        }
        FinishLayout();
    }

    protected override string Save()
    {
        var login = _login.Text.Trim();
        if (_name.Text.Trim().Length < 3) return "Вкажіть ПІБ.";
        if (!Regex.IsMatch(login, @"^[a-zA-Z0-9_.]{3,20}$")) return "Логін: 3–20 латинських літер, цифр, _ або .";
        var db = DataStore.Db;
        if (db.Users.Any(x => x != _u && string.Equals(x.Login, login, StringComparison.OrdinalIgnoreCase))) return "Такий логін уже зайнятий.";
        if (_u == null || _pass.Text.Length > 0)
        {
            if (_pass.Text.Length < 4) return "Пароль має містити щонайменше 4 символи.";
            if (_pass.Text != _pass2.Text) return "Паролі не збігаються.";
        }
        var role = _role.Value<UserRole>();
        if (_u != null && _u.Role == UserRole.Admin && role != UserRole.Admin && db.Users.Count(x => x.Role == UserRole.Admin) == 1)
            return "У системі має залишитись хоча б один адміністратор.";

        var u = _u ?? new User { Id = DataStore.NextId(db.Users, x => x.Id) };
        u.FullName = _name.Text.Trim();
        u.Login = login;
        u.Role = role;
        if (_pass.Text.Length > 0) u.PasswordHash = DataStore.Hash(_pass.Text);
        if (_u == null) db.Users.Add(u);
        DataStore.Log($"Збережено користувача {u.Login}", "user");
        DataStore.Save();
        return null;
    }
}
