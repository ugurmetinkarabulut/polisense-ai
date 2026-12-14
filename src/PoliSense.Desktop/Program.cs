using DevExpress.XtraEditors;
using PoliSense.Core;

namespace PoliSense.Desktop;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        try
        {
            var (book, modelPath) = LocalWorkspace.Open();
            Application.Run(new MainForm(book, modelPath));
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show($"PoliSense başlatılamadı: {ex.Message}", "PoliSense AI",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
