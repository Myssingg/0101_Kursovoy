using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using MTOApp.Models;
using Npgsql;

namespace MTOApp.Views
{
    public partial class BackupView : UserControl
    {
        public BackupView()
        {
            InitializeComponent();
        }

        private void BackupButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "Резервная копия (*.backup)|*.backup",
                FileName = $"mtodb_{DateTime.Now:yyyyMMdd_HHmm}.backup",
            };

            if (dialog.ShowDialog() != true)
            {
                return;
            }

            var pgDump = File.Exists(@"D:\postgres\bin\pg_dump.exe")
                ? @"D:\postgres\bin\pg_dump.exe"
                : "pg_dump";

            var builder = new NpgsqlConnectionStringBuilder(MtoDbContext.ConnectionString);

            var info = new ProcessStartInfo
            {
                FileName = pgDump,
                Arguments =
                    $"-h {builder.Host} -p {builder.Port} -U {builder.Username} -d {builder.Database} "
                    + $"-F c -f \"{dialog.FileName}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
            };
            info.Environment["PGPASSWORD"] = builder.Password ?? string.Empty;

            try
            {
                using var process = Process.Start(info);
                if (process is null)
                {
                    ResultText.Text = "Не удалось запустить pg_dump.";
                    return;
                }

                var error = process.StandardError.ReadToEnd();
                process.WaitForExit();

                if (process.ExitCode == 0 && File.Exists(dialog.FileName))
                {
                    ResultText.Text = $"Резервная копия создана: {dialog.FileName}";
                    MessageBox.Show($"Резервная копия создана:\n{dialog.FileName}", "Резервное копирование",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    ResultText.Text = "Ошибка резервного копирования: " + error.Trim();
                    MessageBox.Show("Не удалось создать резервную копию:\n" + error.Trim(), "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (System.Exception ex)
            {
                ResultText.Text = "Ошибка: " + ex.Message;
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
