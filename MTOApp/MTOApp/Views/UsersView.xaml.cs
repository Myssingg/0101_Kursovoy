using System.Windows;
using System.Windows.Controls;
using MTOApp.Helpers;
using MTOApp.Models;
using MTOApp.ViewModels;
using MTOApp.Windows;

namespace MTOApp.Views
{
    public partial class UsersView : UserControl
    {
        private readonly UsersViewModel _viewModel = new();

        public UsersView()
        {
            InitializeComponent();
            DataContext = _viewModel;
            Loaded += (_, _) => _viewModel.Load();
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            var window = new UserEditWindow { Owner = Window.GetWindow(this) };
            if (window.ShowDialog() == true)
            {
                _viewModel.Load();
            }
        }

        private void EditButton_Click(object sender, RoutedEventArgs e)
        {
            if (_viewModel.Selected is null)
            {
                return;
            }

            var window = new UserEditWindow(_viewModel.Selected.Id) { Owner = Window.GetWindow(this) };
            if (window.ShowDialog() == true)
            {
                _viewModel.Load();
            }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            var selected = _viewModel.Selected;
            if (selected is null)
            {
                return;
            }

            if (AppSession.CurrentUser?.Id == selected.Id)
            {
                MessageBox.Show("Нельзя удалить собственную учётную запись.",
                    "Удаление невозможно", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var answer = MessageBox.Show(
                $"Удалить пользователя «{selected.Login}»?",
                "Удаление пользователя",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            using var db = new MtoDbContext();

            if (selected.RoleId == 3 && db.AppUsers.Count(u => u.IsActive && u.RoleId == 3) <= 1)
            {
                MessageBox.Show("Нельзя удалить последнего активного администратора.",
                    "Удаление невозможно", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var entity = db.AppUsers.FirstOrDefault(x => x.Id == selected.Id);
            if (entity is not null)
            {
                entity.IsActive = false;
                db.SaveChanges();
            }

            _viewModel.Load();
        }
    }
}
