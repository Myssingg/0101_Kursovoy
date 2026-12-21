using System.Windows;
using System.Windows.Input;
using MTOApp.Helpers;
using MTOApp.Services;

namespace MTOApp.Windows
{
    public partial class LoginWindow
    {
        private readonly AuthService _authService = new();

        public LoginWindow()
        {
            InitializeComponent();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            TryLogin();
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                TryLogin();
            }
        }

        private void TryLogin()
        {
            ErrorText.Visibility = Visibility.Collapsed;

            var user = _authService.Authenticate(LoginBox.Text, PasswordBox.Password);
            if (user is null)
            {
                ErrorText.Text = "Неверный логин или пароль, либо учётная запись отключена.";
                ErrorText.Visibility = Visibility.Visible;
                return;
            }

            AppSession.CurrentUser = user;
            new MainWindow().Show();
            Close();
        }
    }
}
