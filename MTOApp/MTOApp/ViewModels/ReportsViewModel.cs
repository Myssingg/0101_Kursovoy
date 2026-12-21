using System.Collections.ObjectModel;
using Microsoft.EntityFrameworkCore;
using MTOApp.Helpers;
using MTOApp.Models;

namespace MTOApp.ViewModels
{
    public class ReportsViewModel : ObservableObject
    {
        private ObservableCollection<Equipment> _presence = new();
        private ObservableCollection<Operation> _movement = new();
        private ObservableCollection<Equipment> _byEmployee = new();

        public ObservableCollection<Equipment> Presence
        {
            get => _presence;
            private set => SetField(ref _presence, value);
        }

        public ObservableCollection<Operation> Movement
        {
            get => _movement;
            private set => SetField(ref _movement, value);
        }

        public ObservableCollection<Equipment> ByEmployee
        {
            get => _byEmployee;
            private set => SetField(ref _byEmployee, value);
        }

        public ObservableCollection<FilterOption> DepartmentOptions { get; } = new();

        public ObservableCollection<FilterOption> EmployeeOptions { get; } = new();

        public void Initialize()
        {
            using var db = new MtoDbContext();

            DepartmentOptions.Clear();
            DepartmentOptions.Add(new FilterOption { Id = null, Name = "Все подразделения" });
            foreach (var department in db.Departments.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name))
            {
                DepartmentOptions.Add(new FilterOption { Id = department.Id, Name = department.Name });
            }

            EmployeeOptions.Clear();
            EmployeeOptions.Add(new FilterOption { Id = null, Name = "Все сотрудники" });
            foreach (var employee in db.Employees.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.FullName))
            {
                EmployeeOptions.Add(new FilterOption { Id = employee.Id, Name = employee.FullName });
            }
        }

        /// <summary>Отчёт 1: наличие оборудования по подразделениям.</summary>
        public void LoadPresence(int? departmentId)
        {
            using var db = new MtoDbContext();

            var writtenOffId = db.EquipmentStatuses.AsNoTracking()
                .Where(s => s.Name == "Списано").Select(s => s.Id).FirstOrDefault();

            var query = db.Equipment
                .AsNoTracking()
                .Where(e => e.IsActive && e.EquipmentStatusId != writtenOffId)
                .Include(e => e.EquipmentType)
                .Include(e => e.EquipmentStatus)
                .Include(e => e.Department)
                .Include(e => e.ResponsibleEmployee)
                .AsQueryable();

            if (departmentId is int id)
            {
                query = query.Where(e => e.DepartmentId == id);
            }

            Presence = new ObservableCollection<Equipment>(
                query.OrderBy(e => e.Department != null ? e.Department.Name : string.Empty)
                    .ThenBy(e => e.InventoryNumber)
                    .ToList());
        }

        /// <summary>Отчёт 2: движение оборудования за период.</summary>
        public void LoadMovement(DateTime? from, DateTime? to)
        {
            using var db = new MtoDbContext();

            var query = db.Operations
                .AsNoTracking()
                .Include(o => o.Equipment)
                .Include(o => o.OperationType)
                .Include(o => o.OperationStatus)
                .Include(o => o.FromDepartment)
                .Include(o => o.ToDepartment)
                .AsQueryable();

            if (from is DateTime fromDate)
            {
                var date = DateOnly.FromDateTime(fromDate);
                query = query.Where(o => o.OperationDate >= date);
            }

            if (to is DateTime toDate)
            {
                var date = DateOnly.FromDateTime(toDate);
                query = query.Where(o => o.OperationDate <= date);
            }

            Movement = new ObservableCollection<Operation>(
                query.OrderBy(o => o.OperationDate).ThenBy(o => o.Id).ToList());
        }

        /// <summary>Отчёт 3: оборудование, закреплённое за сотрудником.</summary>
        public void LoadByEmployee(int? employeeId)
        {
            using var db = new MtoDbContext();

            var query = db.Equipment
                .AsNoTracking()
                .Where(e => e.IsActive)
                .Include(e => e.EquipmentType)
                .Include(e => e.EquipmentStatus)
                .Include(e => e.Department)
                .Include(e => e.ResponsibleEmployee)
                .AsQueryable();

            if (employeeId is int id)
            {
                query = query.Where(e => e.ResponsibleEmployeeId == id);
            }

            ByEmployee = new ObservableCollection<Equipment>(
                query.OrderBy(e => e.InventoryNumber).ToList());
        }
    }
}
