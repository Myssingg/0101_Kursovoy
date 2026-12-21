using System.Windows;
using Microsoft.EntityFrameworkCore;
using MTOApp.Models;
using MTOApp.Helpers;

namespace MTOApp.Windows
{
    public partial class EmployeeEditWindow
    {
        private readonly int? _id;

        /// <summary>Идентификатор сохранённого сотрудника (для выбора в окне пользователя).</summary>
        public int? SavedEmployeeId { get; private set; }

        public EmployeeEditWindow(int? id = null)
        {
            InitializeComponent();
            _id = id;

            Title = id.HasValue ? "Изменение сотрудника" : "Новый сотрудник";
            DialogTitleBar.Title = Title;

            Loaded += Window_Loaded;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            using var db = new MtoDbContext();

            DepartmentBox.ItemsSource = db.Departments.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).ToList();

            if (_id is not int id)
            {
                return;
            }

            var employee = db.Employees.AsNoTracking().FirstOrDefault(x => x.Id == id);
            if (employee is not null)
            {
                FullNameBox.Text = employee.FullName;
                PositionBox.Text = employee.Position;
                DepartmentBox.SelectedValue = employee.DepartmentId;
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Visibility = Visibility.Collapsed;
            if (!AppSession.IsAdmin)
            {
                ShowError("Недостаточно прав.");
                return;
            }


            var fullName = FullNameBox.Text.Trim();
            var position = PositionBox.Text.Trim();

            if (fullName.Length == 0)
            {
                ShowError("Укажите ФИО сотрудника.");
                return;
            }

            if (position.Length == 0)
            {
                ShowError("Укажите должность.");
                return;
            }

            if (DepartmentBox.SelectedValue is not int departmentId)
            {
                ShowError("Выберите подразделение.");
                return;
            }

            using var db = new MtoDbContext();

            Employee entity;
            if (_id is int id)
            {
                entity = db.Employees.First(x => x.Id == id);
            }
            else
            {
                entity = new Employee { IsActive = true };
                db.Employees.Add(entity);
            }

            entity.FullName = fullName;
            entity.Position = position;
            entity.DepartmentId = departmentId;

            db.SaveChanges();
            SavedEmployeeId = entity.Id;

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
