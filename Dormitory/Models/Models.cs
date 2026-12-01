namespace Dormitory.Models;

public enum Gender { Male, Female }
public enum RoomCategory { Standard, Improved, Block }
public enum PaymentMethod { Cash, Card, BankTransfer }
public enum RequestStatus { New, InProgress, Done }
public enum Priority { Low, Normal, High }
public enum UserRole { Admin, Commandant }

/// <summary>Кімната гуртожитку.</summary>
public class Room
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public int Floor { get; set; }
    public int Capacity { get; set; }
    public Gender Gender { get; set; }
    public RoomCategory Category { get; set; }
    public decimal Price { get; set; }
    public double Area { get; set; }
    public string Note { get; set; } = "";

    public override string ToString() => $"Кімната {Number}";
}

/// <summary>Студент (мешканець або претендент на поселення).</summary>
public class Student
{
    public int Id { get; set; }
    public string LastName { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string MiddleName { get; set; } = "";
    public Gender Gender { get; set; }
    public DateTime BirthDate { get; set; }
    public string Faculty { get; set; } = "";
    public string Group { get; set; } = "";
    public int Course { get; set; } = 1;
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public bool IsBenefit { get; set; }

    public int? RoomId { get; set; }
    public DateTime? CheckInDate { get; set; }
    public DateTime? CheckOutDate { get; set; }
    /// <summary>Щомісячна плата, зафіксована при поселенні.</summary>
    public decimal MonthlyFee { get; set; }
    /// <summary>Нарахування за попередні (закриті) періоди проживання.</summary>
    public decimal ClosedCharges { get; set; }
    public string Note { get; set; } = "";

    public string FullName => $"{LastName} {FirstName} {MiddleName}".Trim();
    public string ShortName =>
        $"{LastName} {Initial(FirstName)}{Initial(MiddleName)}".Trim();

    private static string Initial(string s) => string.IsNullOrWhiteSpace(s) ? "" : s[0] + ".";
    public override string ToString() => FullName;
}

/// <summary>Оплата за проживання.</summary>
public class Payment
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    /// <summary>Перший день місяця, за який здійснено оплату.</summary>
    public DateTime Period { get; set; }
    public PaymentMethod Method { get; set; }
    public string Comment { get; set; } = "";
}

/// <summary>Заявка на ремонт / обслуговування.</summary>
public class RepairRequest
{
    public int Id { get; set; }
    public int? RoomId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public Priority Priority { get; set; } = Priority.Normal;
    public RequestStatus Status { get; set; } = RequestStatus.New;
    public DateTime CreatedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
}

/// <summary>Користувач системи.</summary>
public class User
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string FullName { get; set; } = "";
    public UserRole Role { get; set; }
}

/// <summary>Запис журналу подій.</summary>
public class LogEntry
{
    public DateTime Date { get; set; }
    public string Text { get; set; } = "";
    public string Kind { get; set; } = "info";
}

/// <summary>Вся база даних застосунку (серіалізується в JSON).</summary>
public class Database
{
    public List<Room> Rooms { get; set; } = new();
    public List<Student> Students { get; set; } = new();
    public List<Payment> Payments { get; set; } = new();
    public List<RepairRequest> Requests { get; set; } = new();
    public List<User> Users { get; set; } = new();
    public List<LogEntry> Logs { get; set; } = new();
}

/// <summary>Українські назви для перелічень.</summary>
public static class Ua
{
    public static string Text(this Gender g) => g == Gender.Male ? "Чоловіча" : "Жіноча";
    public static string Short(this Gender g) => g == Gender.Male ? "Ч" : "Ж";

    public static string Text(this RoomCategory c) => c switch
    {
        RoomCategory.Improved => "Покращена",
        RoomCategory.Block => "Блок",
        _ => "Стандарт"
    };

    public static string Text(this PaymentMethod m) => m switch
    {
        PaymentMethod.Card => "Картка",
        PaymentMethod.BankTransfer => "Банк. переказ",
        _ => "Готівка"
    };

    public static string Text(this RequestStatus s) => s switch
    {
        RequestStatus.InProgress => "В роботі",
        RequestStatus.Done => "Виконано",
        _ => "Нова"
    };

    public static string Text(this Priority p) => p switch
    {
        Priority.High => "Високий",
        Priority.Low => "Низький",
        _ => "Звичайний"
    };

    public static string Text(this UserRole r) => r == UserRole.Admin ? "Адміністратор" : "Комендант";

    public static readonly string[] Months =
    {
        "Січень", "Лютий", "Березень", "Квітень", "Травень", "Червень",
        "Липень", "Серпень", "Вересень", "Жовтень", "Листопад", "Грудень"
    };

    public static string MonthYear(DateTime d) => $"{Months[d.Month - 1]} {d.Year}";
    public static string Money(decimal v) => v.ToString("#,0.00", System.Globalization.CultureInfo.GetCultureInfo("uk-UA")) + " ₴";
}
