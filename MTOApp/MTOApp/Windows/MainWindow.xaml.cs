using System.Windows;
using System.Windows.Controls;
using MTOApp.Helpers;

namespace MTOApp.Windows
{
    public partial class MainWindow
    {
        public MainWindow()
        {
            InitializeComponent();
            ApplyRole();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            AppSession.CurrentUser = null;
            new LoginWindow().Show();
            Close();
        }

        private void ApplyRole()
        {
            var user = AppSession.CurrentUser;
            if (user is not null)
            {
                Title = $"Учёт оборудования - {user.FullName}";
                WindowTitleBar.Title = Title;
            }

            foreach (var item in MainTabs.Items)
            {
                if (item is TabItem tab)
                {
                    tab.Visibility = Visibility.Collapsed;
                }
            }

            TabEquipment.Visibility = Visibility.Visible;
            TabJournal.Visibility = Visibility.Visible;

            if (AppSession.IsSpecialist)
            {
                TabReports.Visibility = Visibility.Visible;
            }
            else if (AppSession.IsAdmin)
            {
                TabReports.Visibility = Visibility.Visible;
                TabDictionaries.Visibility = Visibility.Visible;
                TabUsers.Visibility = Visibility.Visible;
                TabBackup.Visibility = Visibility.Visible;
            }

            MainTabs.SelectedItem = TabEquipment;
        }
    }
}
