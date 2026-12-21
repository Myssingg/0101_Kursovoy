using System.Collections.ObjectModel;
using Microsoft.EntityFrameworkCore;
using MTOApp.Helpers;
using MTOApp.Models;

namespace MTOApp.ViewModels
{
    public class DictionariesViewModel : ObservableObject
    {
        private ObservableCollection<EquipmentType> _equipmentTypes = new();
        private ObservableCollection<Department> _departments = new();
        private ObservableCollection<Employee> _employees = new();
        private ObservableCollection<Supplier> _suppliers = new();

        public ObservableCollection<EquipmentType> EquipmentTypes
        {
            get => _equipmentTypes;
            private set => SetField(ref _equipmentTypes, value);
        }

        public ObservableCollection<Department> Departments
        {
            get => _departments;
            private set => SetField(ref _departments, value);
        }

        public ObservableCollection<Employee> Employees
        {
            get => _employees;
            private set => SetField(ref _employees, value);
        }

        public ObservableCollection<Supplier> Suppliers
        {
            get => _suppliers;
            private set => SetField(ref _suppliers, value);
        }

        public void Load()
        {
            using var db = new MtoDbContext();

            // коллекции заменяются целиком: после добавления/удаления это сбрасывает
            // «залипшее» состояние выбора в DataGrid
            EquipmentTypes = new ObservableCollection<EquipmentType>(
                db.EquipmentTypes.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).ToList());

            Departments = new ObservableCollection<Department>(
                db.Departments.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).ToList());

            Employees = new ObservableCollection<Employee>(
                db.Employees.AsNoTracking().Where(x => x.IsActive).Include(x => x.Department)
                    .OrderBy(x => x.FullName).ToList());

            Suppliers = new ObservableCollection<Supplier>(
                db.Suppliers.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).ToList());
        }
    }
}
