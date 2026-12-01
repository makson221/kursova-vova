using Dormitory.Data;
using Dormitory.Forms;

namespace Dormitory;

internal static class Program
{
    /// <summary>Точка входу: авторизація → головне вікно (повторно після виходу з облікового запису).</summary>
    [STAThread]
    private static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.DpiUnawareGdiScaled);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException += (_, e) => ShowFatal(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => ShowFatal(e.ExceptionObject as Exception);

        DataStore.Load();

        while (true)
        {
            using var login = new LoginForm();
            if (login.ShowDialog() != DialogResult.OK) break;

            using var main = new MainForm(login.User);
            Application.Run(main);
            if (!main.LoggedOut) break;
        }
        DataStore.Save();
    }

    private static void ShowFatal(Exception ex)
    {
        MessageBox.Show("Сталася непередбачена помилка:\n\n" + ex?.Message, "DormHub",
            MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
