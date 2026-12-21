using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using MTOApp.Models;
using MTOApp.ViewModels;
using MTOApp.Windows;

namespace MTOApp.Views
{
    public partial class DictionariesView : UserControl
    {
        private readonly DictionariesViewModel _viewModel = new();

        public DictionariesView()
        {
            InitializeComponent();
            DataContext = _viewModel;
            Loaded += (_, _) => _viewModel.Load();
        }

        private static string TagOf(object sender)
        {
            return (sender as FrameworkElement)?.Tag as string ?? string.Empty;
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            Window? window = TagOf(sender) switch
            {
                "EquipmentType" => new EquipmentTypeEditWindow(),
                "Department" => new DepartmentEditWindow(),
                "Employee" => new EmployeeEditWindow(),
                "Supplier" => new SupplierEditWindow(),
                _ => null,
            };

            if (window is null)
            {
                return;
            }

            window.Owner = Window.GetWindow(this);
            if (window.ShowDialog() == true)
            {
                _viewModel.Load();
            }
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            Window? window = null;

            switch (TagOf(sender))
            {
                case "EquipmentType":
                    if (TypeGrid.SelectedItem is not EquipmentType type)
                    {
                        Warn();
                        return;
                    }

                    window = new EquipmentTypeEditWindow(type.Id);
                    break;

                case "Department":
                    if (DepartmentGrid.SelectedItem is not Department department)
                    {
                        Warn();
                        return;
                    }

                    window = new DepartmentEditWindow(department.Id);
                    break;

                case "Employee":
                    if (EmployeeGrid.SelectedItem is not Employee employee)
                    {
                        Warn();
                        return;
                    }

                    window = new EmployeeEditWindow(employee.Id);
                    break;

                case "Supplier":
                    if (SupplierGrid.SelectedItem is not Supplier supplier)
                    {
                        Warn();
                        return;
                    }

                    window = new SupplierEditWindow(supplier.Id);
                    break;
            }

            if (window is null)
            {
                return;
            }

            window.Owner = Window.GetWindow(this);
            if (window.ShowDialog() == true)
            {
                _viewModel.Load();
            }
        }

        /// <summary>
        /// Удаление – только мягкое: запись не физически удаляется,
        /// а помечается is_active = false и скрывается из списков.
        /// </summary>
        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            var tag = TagOf(sender);
            var hasSelection = tag switch
            {
                "EquipmentType" => TypeGrid.SelectedItem is not null,
                "Department" => DepartmentGrid.SelectedItem is not null,
                "Employee" => EmployeeGrid.SelectedItem is not null,
                "Supplier" => SupplierGrid.SelectedItem is not null,
                _ => false,
            };

            if (!hasSelection)
            {
                Warn();
                return;
            }

            if (MessageBox.Show("Удалить выбранную запись?", "Удаление",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                return;
            }

            using var db = new MtoDbContext();

            switch (tag)
            {
                case "EquipmentType":
                    if (TypeGrid.SelectedItem is not EquipmentType type)
                    {
                        Warn();
                        return;
                    }

                    if (db.Equipment.Any(x => x.IsActive && x.EquipmentTypeId == type.Id))
                    {
                        Blocked("Вид оборудования используется в реестре оборудования.");
                        return;
                    }

                    db.EquipmentTypes.First(x => x.Id == type.Id).IsActive = false;
                    break;

                case "Department":
                    if (DepartmentGrid.SelectedItem is not Department department)
                    {
                        Warn();
                        return;
                    }

                    if (db.Employees.Any(x => x.IsActive && x.DepartmentId == department.Id) ||
                        db.Equipment.Any(x => x.IsActive && x.DepartmentId == department.Id))
                    {
                        Blocked("Подразделение указано у работающих сотрудников или действующего оборудования.");
                        return;
                    }

                    db.Departments.First(x => x.Id == department.Id).IsActive = false;
                    break;

                case "Employee":
                    if (EmployeeGrid.SelectedItem is not Employee employee)
                    {
                        Warn();
                        return;
                    }

                    if (db.Equipment.Any(x => x.IsActive && x.ResponsibleEmployeeId == employee.Id) ||
                        db.AppUsers.Any(x => x.IsActive && x.EmployeeId == employee.Id))
                    {
                        Blocked("Сотрудник указан ответственным за оборудование или связан с активной учётной записью.");
                        return;
                    }

                    db.Employees.First(x => x.Id == employee.Id).IsActive = false;
                    break;

                case "Supplier":
                    if (SupplierGrid.SelectedItem is not Supplier supplier)
                    {
                        Warn();
                        return;
                    }

                    if (db.Equipment.Any(x => x.IsActive && x.SupplierId == supplier.Id))
                    {
                        Blocked("Поставщик указан в карточках оборудования.");
                        return;
                    }

                    db.Suppliers.First(x => x.Id == supplier.Id).IsActive = false;
                    break;
            }

            db.SaveChanges();
            _viewModel.Load();
        }

        private static void Warn()
        {
            MessageBox.Show("Выберите строку в таблице.", "Внимание",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private static void Blocked(string message)
        {
            MessageBox.Show(message, "Удаление невозможно",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
