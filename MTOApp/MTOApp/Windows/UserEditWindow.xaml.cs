using System.Windows;
using Microsoft.EntityFrameworkCore;
using MTOApp.Helpers;
using MTOApp.Models;

namespace MTOApp.Windows
{
    public partial class UserEditWindow
    {
        private readonly int? _userId;

        public UserEditWindow(int? userId = null)
        {
            InitializeComponent();
            _userId = userId;

            Title = userId.HasValue ? "Изменение пользователя" : "Новый пользователь";
            DialogTitleBar.Title = Title;

            Loaded += Window_Loaded;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            using var db = new MtoDbContext();

            RoleBox.ItemsSource = db.Roles.AsNoTracking().OrderBy(r => r.Id).ToList();
            LoadEmployees(db);

            if (_userId is int id)
            {
                var user = db.AppUsers.AsNoTracking().FirstOrDefault(x => x.Id == id);
                if (user is null)
                {
                    Close();
                    return;
                }

                LoginBox.Text = user.Login;
                RoleBox.SelectedValue = user.RoleId;
                EmployeeBox.SelectedValue = user.EmployeeId;
                PasswordHint.Text = "Оставьте поле пустым, чтобы не менять пароль.";
            }
            else
            {
                PasswordHint.Text = "Пароль обязателен для нового пользователя (не короче 6 символов).";
            }
        }

        private void LoadEmployees(MtoDbContext db, int? selectId = null)
        {
            EmployeeBox.ItemsSource = db.Employees.AsNoTracking()
                .Where(x => x.IsActive).OrderBy(x => x.FullName).ToList();

            if (selectId is int id)
            {
                EmployeeBox.SelectedValue = id;
            }
        }

        private void AddEmployeeButton_Click(object sender, RoutedEventArgs e)
        {
            var window = new EmployeeEditWindow { Owner = this };
            if (window.ShowDialog() != true)
            {
                return;
            }

            using var db = new MtoDbContext();
            LoadEmployees(db, window.SavedEmployeeId);
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Visibility = Visibility.Collapsed;
            if (!AppSession.IsAdmin)
            {
                ShowError("Недостаточно прав.");
                return;
            }


            var login = LoginBox.Text.Trim();
            var password = PasswordBox.Password;

            if (login.Length == 0)
            {
                ShowError("Укажите логин.");
                return;
            }

            if (RoleBox.SelectedValue is not int roleId)
            {
                ShowError("Выберите роль.");
                return;
            }

            int? employeeId = EmployeeBox.SelectedValue as int?;
            if (_userId is null && employeeId is null)
            {
                ShowError("Выберите сотрудника (если его нет в списке – добавьте кнопкой «Добавить сотрудника»).");
                return;
            }

            if (_userId is null && password.Length == 0)
            {
                ShowError("Укажите пароль.");
                return;
            }

            if (password.Length > 0 && password.Length < 6)
            {
                ShowError("Пароль должен быть не короче 6 символов.");
                return;
            }

            using var db = new MtoDbContext();

            if (db.AppUsers.Any(u => u.Login == login && u.Id != (_userId ?? 0) && u.IsActive))
            {
                ShowError("Пользователь с таким логином уже есть.");
                return;
            }

            if (_userId is int currentUserId)
            {
                var current = db.AppUsers.FirstOrDefault(u => u.Id == currentUserId);
                if (current is { IsActive: true, RoleId: 3 } && roleId != 3 &&
                    !db.AppUsers.Any(u => u.IsActive && u.RoleId == 3 && u.Id != currentUserId))
                {
                    ShowError("Нельзя снять роль администратора у последнего активного администратора.");
                    return;
                }
            }

            var employee = employeeId is int employeeKey
                ? db.Employees.FirstOrDefault(x => x.Id == employeeKey)
                : null;

            if (employeeId is not null && employee is null)
            {
                ShowError("Сотрудник не найден.");
                return;
            }

            AppUser user;
            if (_userId is int id)
            {
                user = db.AppUsers.First(u => u.Id == id);
            }
            else
            {
                user = new AppUser { IsActive = true, CreatedAt = DateTime.Now };
                db.AppUsers.Add(user);
            }

            user.Login = login;
            user.RoleId = roleId;

            if (employee is not null)
            {
                user.FullName = employee.FullName; // ФИО берётся из карточки сотрудника
                user.EmployeeId = employee.Id;
            }
            else
            {
                // учётная запись без сотрудника (например, системный администратор)
                user.EmployeeId = null;
                if (string.IsNullOrWhiteSpace(user.FullName))
                {
                    user.FullName = login;
                }
            }

            if (password.Length > 0)
            {
                var salt = PasswordHelper.GenerateSalt();
                user.PasswordSalt = salt;
                user.PasswordHash = PasswordHelper.Hash(salt, password);
            }

            db.SaveChanges();

            DialogResult = true;
            Close();
        }

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorText.Visibility = Visibility.Visible;
        }
    }
}
