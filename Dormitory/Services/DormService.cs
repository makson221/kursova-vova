using Dormitory.Data;
using Dormitory.Models;

namespace Dormitory.Services;

/// <summary>Бізнес-логіка гуртожитку: поселення, виселення, нарахування, статистика.</summary>
public static class DormService
{
    private static Database Db => DataStore.Db;

    // ───────────── Кімнати ─────────────

    public static Room RoomById(int? id) => id == null ? null : Db.Rooms.FirstOrDefault(r => r.Id == id);
    public static Room RoomOf(Student s) => RoomById(s.RoomId);
    public static string RoomNumber(int? roomId) => RoomById(roomId)?.Number ?? "—";

    public static List<Student> Residents(Room r) =>
        Db.Students.Where(s => s.RoomId == r.Id).OrderBy(s => s.LastName).ToList();

    public static int Occupied(Room r) => Db.Students.Count(s => s.RoomId == r.Id);
    public static int Free(Room r) => Math.Max(0, r.Capacity - Occupied(r));

    public static string RoomStatus(Room r)
    {
        int occ = Occupied(r);
        if (occ == 0) return "Вільна";
        return occ >= r.Capacity ? "Заповнена" : "Частково";
    }

    public static string CheckDeleteRoom(Room r)
    {
        if (Occupied(r) > 0) return "У кімнаті проживають студенти. Спочатку виселіть або переселіть їх.";
        return null;
    }

    public static void DeleteRoom(Room r)
    {
        foreach (var req in Db.Requests.Where(q => q.RoomId == r.Id)) req.RoomId = null;
        Db.Rooms.Remove(r);
        DataStore.Log($"Видалено кімнату {r.Number}", "warn");
        DataStore.Save();
    }

    // ───────────── Фінанси ─────────────

    public static decimal FeeFor(Room r, Student s) => s.IsBenefit ? Math.Round(r.Price * 0.5m, 2) : r.Price;

    /// <summary>Кількість календарних місяців проживання (місяць заселення включно).</summary>
    public static int MonthsBetween(DateTime from, DateTime to)
    {
        if (to < from) return 0;
        return (to.Year - from.Year) * 12 + to.Month - from.Month + 1;
    }

    public static decimal CurrentStayCharges(Student s, DateTime? asOf = null)
    {
        if (s.RoomId == null || s.CheckInDate == null) return 0;
        return MonthsBetween(s.CheckInDate.Value, asOf ?? DateTime.Today) * s.MonthlyFee;
    }

    public static decimal Accrued(Student s) => s.ClosedCharges + CurrentStayCharges(s);
    public static decimal Paid(Student s) => Db.Payments.Where(p => p.StudentId == s.Id).Sum(p => p.Amount);
    /// <summary>Додатне значення — борг, від'ємне — переплата.</summary>
    public static decimal Balance(Student s) => Accrued(s) - Paid(s);

    public static IEnumerable<(Student Student, decimal Debt)> Debtors() =>
        Db.Students.Select(s => (s, Balance(s))).Where(x => x.Item2 > 0.009m).OrderByDescending(x => x.Item2);

    // ───────────── Студенти ─────────────

    public static string StatusText(Student s)
    {
        if (s.RoomId != null) return "Проживає";
        if (s.CheckOutDate != null) return "Виселений";
        return "Очікує";
    }

    /// <summary>Перевірка можливості поселення. Повертає текст помилки або null.</summary>
    public static string CheckSettle(Student s, Room r)
    {
        if (r == null) return "Оберіть кімнату.";
        if (s.RoomId == r.Id) return "Студент уже проживає в цій кімнаті.";
        if (r.Gender != s.Gender) return $"Кімната {r.Number} — {r.Gender.Text().ToLower()}, не відповідає статі студента.";
        if (Free(r) <= 0) return $"У кімнаті {r.Number} немає вільних місць.";
        return null;
    }

    public static IEnumerable<Room> SuitableRooms(Student s) =>
        Db.Rooms.Where(r => r.Gender == s.Gender && r.Id != s.RoomId && Free(r) > 0)
                .OrderBy(r => r.Floor).ThenBy(r => r.Number);

    /// <summary>Поселення або переселення студента.</summary>
    public static void Settle(Student s, Room r, DateTime date)
    {
        var err = CheckSettle(s, r);
        if (err != null) throw new InvalidOperationException(err);

        var old = RoomOf(s);
        if (old != null && s.CheckInDate != null)
        {
            // Закриваємо попередній період: місяць переселення оплачується вже за новим тарифом
            int months = Math.Max(0, MonthsBetween(s.CheckInDate.Value, date) - 1);
            s.ClosedCharges += months * s.MonthlyFee;
            DataStore.Log($"{s.ShortName} переселено з кімнати {old.Number} до {r.Number}", "move");
        }
        else
        {
            DataStore.Log($"{s.ShortName} поселено до кімнати {r.Number}", "in");
        }

        s.RoomId = r.Id;
        s.CheckInDate = date.Date;
        s.CheckOutDate = null;
        s.MonthlyFee = FeeFor(r, s);
        DataStore.Save();
    }

    public static void Evict(Student s, DateTime date)
    {
        var room = RoomOf(s);
        if (room == null) throw new InvalidOperationException("Студент не проживає в гуртожитку.");
        if (s.CheckInDate != null)
            s.ClosedCharges += MonthsBetween(s.CheckInDate.Value, date) * s.MonthlyFee;
        s.RoomId = null;
        s.CheckInDate = null;
        s.CheckOutDate = date.Date;
        DataStore.Log($"{s.ShortName} виселено з кімнати {room.Number}", "out");
        DataStore.Save();
    }

    public static void DeleteStudent(Student s)
    {
        Db.Payments.RemoveAll(p => p.StudentId == s.Id);
        Db.Students.Remove(s);
        DataStore.Log($"Видалено картку студента {s.ShortName}", "warn");
        DataStore.Save();
    }

    // ───────────── Статистика ─────────────

    public static int TotalPlaces => Db.Rooms.Sum(r => r.Capacity);
    public static int Living => Db.Students.Count(s => s.RoomId != null);
    public static int FreePlaces => TotalPlaces - Living;
    public static double OccupancyRate => TotalPlaces == 0 ? 0 : (double)Living / TotalPlaces;
    public static decimal TotalDebt => Debtors().Sum(d => d.Debt);
    public static int OpenRequests => Db.Requests.Count(r => r.Status != RequestStatus.Done);

    public static decimal PaidInMonth(DateTime month) =>
        Db.Payments.Where(p => p.Date.Year == month.Year && p.Date.Month == month.Month).Sum(p => p.Amount);
}
