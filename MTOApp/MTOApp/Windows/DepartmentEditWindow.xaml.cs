using System.Windows;
using MTOApp.Models;
using MTOApp.Helpers;

namespace MTOApp.Windows
{
    public partial class DepartmentEditWindow
    {
        private readonly int? _id;

        public DepartmentEditWindow(int? id = null)
        {
            InitializeComponent();
            _id = id;

            Title = id.HasValue ? "Изменение подразделения" : "Новое подразделение";
            DialogTitleBar.Title = Title;

            Loaded += Window_Loaded;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            if (_id is not int id)
            {
                return;
            }

            using var db = new MtoDbContext();
            var entity = db.Departments.FirstOrDefault(x => x.Id == id);
            if (entity is not null)
            {
                NameBox.Text = entity.Name;
                DescriptionBox.Text = entity.Description ?? string.Empty;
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


            var name = NameBox.Text.Trim();
            if (name.Length == 0)
            {
                ShowError("Укажите наименование подразделения.");
                return;
            }

            using var db = new MtoDbContext();
            if (db.Departments.Any(x => x.Name == name && x.Id != (_id ?? 0) && x.IsActive))
            {
                ShowError("Подразделение с таким наименованием уже есть.");
                return;
            }

            Department entity;
            if (_id is int id)
            {
                entity = db.Departments.First(x => x.Id == id);
            }
            else
            {
                entity = new Department { IsActive = true };
                db.Departments.Add(entity);
            }

            entity.Name = name;
            entity.Description = string.IsNullOrWhiteSpace(DescriptionBox.Text)
                ? null
                : DescriptionBox.Text.Trim();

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
