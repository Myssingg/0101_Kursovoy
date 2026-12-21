using System.Windows;
using MTOApp.Windows;

namespace MTOApp
{
    public partial class App : Application
    {
        public App()
        {
            // Глобальный перехват ошибок: пользователь видит понятное сообщение,
            // а не аварийное завершение приложения.
            DispatcherUnhandledException += (_, args) =>
            {
                MessageBox.Show(
                    "Не удалось выполнить операцию. " + args.Exception.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                args.Handled = true;
            };
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            new LoginWindow().Show();
        }
    }
}
