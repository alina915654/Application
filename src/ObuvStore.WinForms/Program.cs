using System;
using System.Windows.Forms;
using ObuvStore.WinForms.Forms;

namespace ObuvStore.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.ThreadException += (_, args) => MessageBox.Show(
            args.Exception.Message,
            "Ошибка приложения",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);

        Application.Run(new LoginForm());
    }
}
