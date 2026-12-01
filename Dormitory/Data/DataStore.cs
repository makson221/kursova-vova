using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dormitory.Models;

namespace Dormitory.Data;

/// <summary>
/// Сховище даних: зберігає всю базу в одному JSON-файлі поруч із програмою (data/dormitory.json).
/// </summary>
public static class DataStore
{
    public static Database Db { get; private set; } = new();

    public static string FilePath =>
        Path.Combine(AppContext.BaseDirectory, "data", "dormitory.json");

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    public static void Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var json = File.ReadAllText(FilePath, Encoding.UTF8);
                Db = JsonSerializer.Deserialize<Database>(json, Options) ?? new Database();
            }
            else
            {
                Db = SeedData.Create();
                Save();
            }
        }
        catch (Exception ex)
        {
            // Пошкоджений файл: зберігаємо резервну копію і стартуємо з демо-даними
            try { File.Copy(FilePath, FilePath + ".broken", true); } catch { /* ignore */ }
            Db = SeedData.Create();
            Log("Не вдалося прочитати базу: " + ex.Message, "warn");
            Save();
        }

        if (Db.Users.Count == 0)
        {
            Db.Users.Add(new User { Id = 1, Login = "admin", PasswordHash = Hash("admin"), FullName = "Адміністратор", Role = UserRole.Admin });
            Save();
        }
    }

    public static void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        var tmp = FilePath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(Db, Options), Encoding.UTF8);
        File.Copy(tmp, FilePath, true);
        File.Delete(tmp);
    }

    public static int NextId<T>(IEnumerable<T> items, Func<T, int> id) =>
        items.Any() ? items.Max(id) + 1 : 1;

    public static void Log(string text, string kind = "info")
    {
        Db.Logs.Insert(0, new LogEntry { Date = DateTime.Now, Text = text, Kind = kind });
        if (Db.Logs.Count > 300) Db.Logs.RemoveRange(300, Db.Logs.Count - 300);
    }

    public static string Hash(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes("dorm$" + password));
        return Convert.ToHexString(bytes);
    }

    public static User Authenticate(string login, string password)
    {
        var hash = Hash(password);
        return Db.Users.FirstOrDefault(u =>
            string.Equals(u.Login, login?.Trim(), StringComparison.OrdinalIgnoreCase) && u.PasswordHash == hash);
    }
}
