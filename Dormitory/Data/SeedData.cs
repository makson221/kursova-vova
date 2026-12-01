using Dormitory.Models;
using Dormitory.Services;

namespace Dormitory.Data;

/// <summary>Демонстраційні дані, що створюються при першому запуску.</summary>
public static class SeedData
{
    private static readonly string[] MaleLast = { "Коваленко", "Шевченко", "Бондаренко", "Ткаченко", "Кравченко", "Олійник", "Мельник", "Савчук", "Поліщук", "Лисенко", "Мороз", "Гончаренко", "Руденко", "Захарчук", "Марченко", "Петренко", "Іваненко", "Литвин", "Козак", "Ярошенко" };
    private static readonly string[] MaleFirst = { "Андрій", "Олександр", "Максим", "Дмитро", "Іван", "Богдан", "Тарас", "Володимир", "Артем", "Назар", "Денис", "Юрій", "Остап", "Віктор", "Микола" };
    private static readonly string[] MaleMiddle = { "Андрійович", "Олександрович", "Миколайович", "Іванович", "Петрович", "Васильович", "Сергійович", "Богданович" };
    private static readonly string[] FemaleLast = { "Коваленко", "Шевченко", "Бондар", "Ткачук", "Кравець", "Олійник", "Мельничук", "Савченко", "Лисенко", "Мороз", "Руденко", "Марченко", "Петренко", "Литвиненко", "Гнатюк", "Дячук" };
    private static readonly string[] FemaleFirst = { "Анна", "Олена", "Марія", "Софія", "Дарина", "Вікторія", "Юлія", "Ірина", "Катерина", "Анастасія", "Христина", "Оксана", "Діана", "Яна" };
    private static readonly string[] FemaleMiddle = { "Андріївна", "Олександрівна", "Миколаївна", "Іванівна", "Петрівна", "Василівна", "Сергіївна", "Богданівна" };

    public static readonly string[] Faculties =
    {
        "ФІТ", "Економічний", "Юридичний", "Механічний", "Філологічний", "Енергетичний"
    };

    private static readonly Dictionary<string, string> GroupPrefix = new()
    {
        ["ФІТ"] = "КН", ["Економічний"] = "ЕК", ["Юридичний"] = "ПР",
        ["Механічний"] = "МХ", ["Філологічний"] = "ФЛ", ["Енергетичний"] = "ЕН"
    };

    public static Database Create()
    {
        var rnd = new Random(2026);
        var db = new Database();
        var today = DateTime.Today;

        db.Users.Add(new User { Id = 1, Login = "admin", PasswordHash = DataStore.Hash("admin"), FullName = "Головний адміністратор", Role = UserRole.Admin });
        db.Users.Add(new User { Id = 2, Login = "komendant", PasswordHash = DataStore.Hash("1234"), FullName = "Петренко Галина Іванівна", Role = UserRole.Commandant });

        // Кімнати: 4 поверхи по 8 кімнат. 1–2 поверх — чоловічі, 3–4 — жіночі.
        int id = 1;
        for (int floor = 1; floor <= 4; floor++)
        {
            for (int n = 1; n <= 8; n++)
            {
                var cat = n <= 2 ? RoomCategory.Improved : (n >= 7 ? RoomCategory.Block : RoomCategory.Standard);
                int cap = cat == RoomCategory.Improved ? 2 : (cat == RoomCategory.Block ? 4 : 3);
                db.Rooms.Add(new Room
                {
                    Id = id++,
                    Number = $"{floor}{n:00}",
                    Floor = floor,
                    Capacity = cap,
                    Gender = floor <= 2 ? Gender.Male : Gender.Female,
                    Category = cat,
                    Price = cat switch { RoomCategory.Improved => 1450m, RoomCategory.Block => 950m, _ => 1100m },
                    Area = cap * 6 + rnd.Next(0, 4)
                });
            }
        }

        // Студенти
        int sid = 1;
        var used = new HashSet<string>();
        for (int i = 0; i < 74; i++)
        {
            bool male = i % 2 == 0;
            string last, first, middle;
            do
            {
                last = male ? MaleLast[rnd.Next(MaleLast.Length)] : FemaleLast[rnd.Next(FemaleLast.Length)];
                first = male ? MaleFirst[rnd.Next(MaleFirst.Length)] : FemaleFirst[rnd.Next(FemaleFirst.Length)];
                middle = male ? MaleMiddle[rnd.Next(MaleMiddle.Length)] : FemaleMiddle[rnd.Next(FemaleMiddle.Length)];
            } while (!used.Add(last + first + middle));

            var faculty = Faculties[rnd.Next(Faculties.Length)];
            int course = rnd.Next(1, 5);
            db.Students.Add(new Student
            {
                Id = sid++,
                LastName = last,
                FirstName = first,
                MiddleName = middle,
                Gender = male ? Gender.Male : Gender.Female,
                BirthDate = new DateTime(today.Year - 17 - course, rnd.Next(1, 13), rnd.Next(1, 28)),
                Faculty = faculty,
                Group = $"{GroupPrefix[faculty]}-{course}{rnd.Next(1, 4)}",
                Course = course,
                Phone = $"+380{new[] { 50, 63, 66, 67, 68, 73, 93, 97, 98 }[rnd.Next(9)]}{rnd.Next(1000000, 9999999)}",
                Email = $"student{sid}@univ.edu.ua",
                IsBenefit = rnd.Next(10) == 0
            });
        }

        // Поселення
        var startOfYear = new DateTime(today.Month >= 9 ? today.Year : today.Year - 1, 9, 1);
        foreach (var s in db.Students.Take(66))
        {
            var room = db.Rooms
                .Where(r => r.Gender == s.Gender && db.Students.Count(x => x.RoomId == r.Id) < r.Capacity)
                .OrderBy(_ => rnd.Next())
                .FirstOrDefault();
            if (room == null) continue;
            var date = startOfYear.AddDays(rnd.Next(0, Math.Max(1, (today - startOfYear).Days / 2)));
            s.RoomId = room.Id;
            s.CheckInDate = date;
            s.MonthlyFee = DormService.FeeFor(room, s);
        }

        // Оплати
        int pid = 1;
        foreach (var s in db.Students.Where(x => x.RoomId != null))
        {
            var months = DormService.MonthsBetween(s.CheckInDate!.Value, today);
            int paidMonths = rnd.Next(10) < 7 ? months : Math.Max(0, months - rnd.Next(1, 3));
            for (int m = 0; m < paidMonths; m++)
            {
                var period = new DateTime(s.CheckInDate.Value.Year, s.CheckInDate.Value.Month, 1).AddMonths(m);
                var payDate = period.AddDays(rnd.Next(0, 20));
                if (payDate > today) payDate = today;
                db.Payments.Add(new Payment
                {
                    Id = pid++,
                    StudentId = s.Id,
                    Amount = s.MonthlyFee,
                    Date = payDate,
                    Period = period,
                    Method = (PaymentMethod)rnd.Next(3)
                });
            }
        }

        // Заявки
        var reqs = new (string Title, string Desc, Priority P, RequestStatus S)[]
        {
            ("Протікає кран", "У ванній кімнаті постійно капає вода з крана.", Priority.Normal, RequestStatus.New),
            ("Не працює розетка", "Біля столу не працює розетка, іскрить.", Priority.High, RequestStatus.InProgress),
            ("Заміна лампи", "Перегоріла лампа в коридорі блоку.", Priority.Low, RequestStatus.Done),
            ("Зламаний замок", "Замок вхідних дверей заїдає.", Priority.High, RequestStatus.New),
            ("Холодна батарея", "Радіатор опалення ледь теплий.", Priority.Normal, RequestStatus.InProgress),
            ("Розбите вікно", "Тріщина на склі у вікні.", Priority.Normal, RequestStatus.Done),
            ("Засмічена раковина", "Вода погано стікає.", Priority.Low, RequestStatus.New)
        };
        int rid = 1;
        foreach (var r in reqs)
        {
            var created = today.AddDays(-rnd.Next(1, 40)).AddHours(rnd.Next(8, 20));
            db.Requests.Add(new RepairRequest
            {
                Id = rid++,
                RoomId = db.Rooms[rnd.Next(db.Rooms.Count)].Id,
                Title = r.Title,
                Description = r.Desc,
                Priority = r.P,
                Status = r.S,
                CreatedAt = created,
                ClosedAt = r.S == RequestStatus.Done ? created.AddDays(rnd.Next(1, 5)) : null
            });
        }

        db.Logs.Add(new LogEntry { Date = DateTime.Now, Text = "Створено демонстраційну базу даних", Kind = "info" });
        return db;
    }
}
