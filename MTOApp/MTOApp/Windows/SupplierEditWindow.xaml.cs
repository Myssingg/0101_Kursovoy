using System.Windows;
using MTOApp.Models;
using MTOApp.Helpers;

namespace MTOApp.Windows
{
    public partial class SupplierEditWindow
    {
        private readonly int? _id;

        public SupplierEditWindow(int? id = null)
        {
            InitializeComponent();
            _id = id;

            Title = id.HasValue ? "Изменение поставщика" : "Новый поставщик";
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
            var supplier = db.Suppliers.FirstOrDefault(x => x.Id == id);
            if (supplier is not null)
            {
                NameBox.Text = supplier.Name;
                ContactPersonBox.Text = supplier.ContactPerson ?? string.Empty;
                PhoneBox.Text = supplier.Phone ?? string.Empty;
                EmailBox.Text = supplier.Email ?? string.Empty;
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
                ShowError("Укажите наименование поставщика.");
                return;
            }

            using var db = new MtoDbContext();
            if (db.Suppliers.Any(x => x.Name == name && x.Id != (_id ?? 0) && x.IsActive))
            {
                ShowError("Поставщик с таким наименованием уже есть.");
                return;
            }

            Supplier entity;
            if (_id is int id)
            {
                entity = db.Suppliers.First(x => x.Id == id);
            }
            else
            {
                entity = new Supplier { IsActive = true };
                db.Suppliers.Add(entity);
            }

            entity.Name = name;
            entity.ContactPerson = EmptyToNull(ContactPersonBox.Text);
            entity.Phone = EmptyToNull(PhoneBox.Text);
            entity.Email = EmptyToNull(EmailBox.Text);

            db.SaveChanges();

            DialogResult = true;
            Close();
        }

        private void ShowError(string message)
        {
            ErrorText.Text = message;
            ErrorText.Visibility = Visibility.Visible;
        }

        private static string? EmptyToNull(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
