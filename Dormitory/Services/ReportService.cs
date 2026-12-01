using System.Text;
using Dormitory.Data;
using Dormitory.Models;

namespace Dormitory.Services;

/// <summary>Табличний звіт: заголовок, колонки, рядки, підсумок.</summary>
public class Report
{
    public string Title { get; init; } = "";
    public string[] Headers { get; init; } = Array.Empty<string>();
    public bool[] RightAlign { get; init; } = Array.Empty<bool>();
    public List<string[]> Rows { get; } = new();
    public List<string> Footer { get; } = new();

    /// <summary>Форматує звіт як моноширинну текстову таблицю.</summary>
    public string ToText()
    {
        var widths = Headers.Select((h, i) => Math.Max(h.Length, Rows.Count == 0 ? 0 : Rows.Max(r => r[i].Length))).ToArray();
        var sb = new StringBuilder();
        string line = "+" + string.Join("+", widths.Select(w => new string('-', w + 2))) + "+";
        sb.AppendLine(Title.ToUpper());
        sb.AppendLine($"Сформовано: {DateTime.Now:dd.MM.yyyy HH:mm}");
        sb.AppendLine();
        sb.AppendLine(line);
        sb.AppendLine("| " + string.Join(" | ", Headers.Select((h, i) => h.PadRight(widths[i]))) + " |");
        sb.AppendLine(line.Replace('-', '='));
        foreach (var r in Rows)
            sb.AppendLine("| " + string.Join(" | ", r.Select((c, i) => i < RightAlign.Length && RightAlign[i] ? c.PadLeft(widths[i]) : c.PadRight(widths[i]))) + " |");
        sb.AppendLine(line);
        foreach (var f in Footer) sb.AppendLine(f);
        return sb.ToString();
    }

    /// <summary>CSV з роздільником «;» та BOM — коректно відкривається в Excel.</summary>
    public string ToCsv()
    {
        static string Esc(string s) => s.Contains(';') || s.Contains('"') ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(";", Headers.Select(Esc)));
        foreach (var r in Rows) sb.AppendLine(string.Join(";", r.Select(Esc)));
        return sb.ToString();
    }
}

/// <summary>Генерація звітів.</summary>
public static class ReportService
{
    private static Database Db => DataStore.Db;
    private static string M(decimal v) => v.ToString("0.00");

    public static readonly (string Key, string Title, string Description)[] Catalog =
    {
        ("residents", "Список мешканців", "Усі студенти, що проживають, за кімнатами"),
        ("rooms", "Заселеність кімнат", "Місткість, зайнятість та вільні місця"),
        ("debtors", "Відомість боржників", "Нараховано, сплачено, заборгованість"),
        ("payments", "Надходження за місяць", "Платежі поточного місяця"),
        ("faculty", "Статистика по факультетах", "Кількість мешканців і борг за факультетами"),
        ("requests", "Заявки на ремонт", "Відкриті та виконані заявки")
    };

    public static Report Build(string key) => key switch
    {
        "residents" => Residents(),
        "rooms" => Rooms(),
        "debtors" => Debtors(),
        "payments" => Payments(DateTime.Today),
        "faculty" => Faculty(),
        "requests" => Requests(),
        _ => throw new ArgumentException(key)
    };

    private static Report Residents()
    {
        var rep = new Report
        {
            Title = "Список мешканців гуртожитку",
            Headers = new[] { "№", "Кімната", "ПІБ", "Факультет", "Група", "Заселено", "Тариф" },
            RightAlign = new[] { true, false, false, false, false, false, true }
        };
        int n = 1;
        foreach (var s in Db.Students.Where(s => s.RoomId != null)
                     .OrderBy(s => DormService.RoomOf(s).Floor).ThenBy(s => DormService.RoomNumber(s.RoomId)).ThenBy(s => s.LastName))
            rep.Rows.Add(new[] { (n++).ToString(), DormService.RoomNumber(s.RoomId), s.FullName, s.Faculty, s.Group, $"{s.CheckInDate:dd.MM.yyyy}", M(s.MonthlyFee) });
        rep.Footer.Add($"Усього мешканців: {n - 1}");
        return rep;
    }

    private static Report Rooms()
    {
        var rep = new Report
        {
            Title = "Заселеність кімнат",
            Headers = new[] { "Кімната", "Поверх", "Тип", "Категорія", "Місць", "Зайнято", "Вільно", "Ціна" },
            RightAlign = new[] { false, true, false, false, true, true, true, true }
        };
        foreach (var r in Db.Rooms.OrderBy(r => r.Floor).ThenBy(r => r.Number))
            rep.Rows.Add(new[] { r.Number, r.Floor.ToString(), r.Gender.Text(), r.Category.Text(), r.Capacity.ToString(),
                DormService.Occupied(r).ToString(), DormService.Free(r).ToString(), M(r.Price) });
        rep.Footer.Add($"Усього місць: {DormService.TotalPlaces}, зайнято: {DormService.Living}, вільно: {DormService.FreePlaces}");
        rep.Footer.Add($"Коефіцієнт заселеності: {DormService.OccupancyRate:P1}");
        return rep;
    }

    private static Report Debtors()
    {
        var rep = new Report
        {
            Title = "Відомість боржників",
            Headers = new[] { "№", "ПІБ", "Кімната", "Нараховано", "Сплачено", "Борг" },
            RightAlign = new[] { true, false, false, true, true, true }
        };
        int n = 1;
        foreach (var (s, debt) in DormService.Debtors())
            rep.Rows.Add(new[] { (n++).ToString(), s.FullName, DormService.RoomNumber(s.RoomId), M(DormService.Accrued(s)), M(DormService.Paid(s)), M(debt) });
        rep.Footer.Add($"Боржників: {n - 1}. Загальна сума заборгованості: {M(DormService.TotalDebt)} грн");
        return rep;
    }

    private static Report Payments(DateTime month)
    {
        var rep = new Report
        {
            Title = $"Надходження оплати — {Ua.MonthYear(month)}",
            Headers = new[] { "Дата", "ПІБ", "Період", "Спосіб", "Сума" },
            RightAlign = new[] { false, false, false, false, true }
        };
        var list = Db.Payments.Where(p => p.Date.Year == month.Year && p.Date.Month == month.Month).OrderBy(p => p.Date).ToList();
        foreach (var p in list)
        {
            var s = Db.Students.FirstOrDefault(x => x.Id == p.StudentId);
            rep.Rows.Add(new[] { p.Date.ToString("dd.MM.yyyy"), s?.FullName ?? "—", Ua.MonthYear(p.Period), p.Method.Text(), M(p.Amount) });
        }
        rep.Footer.Add($"Кількість платежів: {list.Count}. Разом: {M(list.Sum(p => p.Amount))} грн");
        foreach (var g in list.GroupBy(p => p.Method))
            rep.Footer.Add($"  {g.Key.Text()}: {M(g.Sum(p => p.Amount))} грн");
        return rep;
    }

    private static Report Faculty()
    {
        var rep = new Report
        {
            Title = "Статистика по факультетах",
            Headers = new[] { "Факультет", "Студентів", "Проживає", "Пільговиків", "Борг" },
            RightAlign = new[] { false, true, true, true, true }
        };
        foreach (var g in Db.Students.GroupBy(s => s.Faculty).OrderBy(g => g.Key))
            rep.Rows.Add(new[] { g.Key, g.Count().ToString(), g.Count(s => s.RoomId != null).ToString(),
                g.Count(s => s.IsBenefit).ToString(), M(g.Sum(s => Math.Max(0, DormService.Balance(s)))) });
        rep.Footer.Add($"Усього студентів у базі: {Db.Students.Count}");
        return rep;
    }

    private static Report Requests()
    {
        var rep = new Report
        {
            Title = "Заявки на ремонт",
            Headers = new[] { "№", "Дата", "Місце", "Тема", "Пріоритет", "Статус" },
            RightAlign = new[] { true, false, false, false, false, false }
        };
        foreach (var r in Db.Requests.OrderBy(r => r.Status).ThenByDescending(r => r.Priority))
            rep.Rows.Add(new[] { r.Id.ToString(), r.CreatedAt.ToString("dd.MM.yyyy"), r.RoomId == null ? "Загальне" : DormService.RoomNumber(r.RoomId),
                r.Title, r.Priority.Text(), r.Status.Text() });
        rep.Footer.Add($"Відкритих: {DormService.OpenRequests}, виконаних: {Db.Requests.Count(r => r.Status == RequestStatus.Done)}");
        return rep;
    }
}
