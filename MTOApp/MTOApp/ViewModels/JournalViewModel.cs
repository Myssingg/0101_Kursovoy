using System.Collections.ObjectModel;
using Microsoft.EntityFrameworkCore;
using MTOApp.Helpers;
using MTOApp.Models;

namespace MTOApp.ViewModels
{
    public class JournalViewModel : ObservableObject
    {
        private ObservableCollection<Operation> _items = new();
        private Operation? _selected;

        public ObservableCollection<Operation> Items
        {
            get => _items;
            private set => SetField(ref _items, value);
        }

        public Operation? Selected
        {
            get => _selected;
            set
            {
                if (SetField(ref _selected, value))
                {
                    OnPropertyChanged(nameof(CanConfirm));
                    OnPropertyChanged(nameof(HasSelection));
                }
            }
        }

        /// <summary>Подтвердить/отклонить можно только операцию, ожидающую подтверждения.</summary>
        public bool CanConfirm => Selected is { OperationStatusId: 1 };

        public bool HasSelection => Selected is not null;

        public ObservableCollection<FilterOption> TypeOptions { get; } = new();

        public ObservableCollection<FilterOption> StatusOptions { get; } = new();

        public void Initialize()
        {
            using var db = new MtoDbContext();

            TypeOptions.Clear();
            TypeOptions.Add(new FilterOption { Id = null, Name = "Все типы" });
            foreach (var type in db.OperationTypes.AsNoTracking().OrderBy(t => t.Id))
            {
                TypeOptions.Add(new FilterOption { Id = type.Id, Name = type.Name });
            }

            StatusOptions.Clear();
            StatusOptions.Add(new FilterOption { Id = null, Name = "Все статусы" });
            foreach (var status in db.OperationStatuses.AsNoTracking().OrderBy(s => s.Id))
            {
                StatusOptions.Add(new FilterOption { Id = status.Id, Name = status.Name });
            }
        }

        public void Load(string? search, DateTime? from, DateTime? to, int? typeId, int? statusId)
        {
            using var db = new MtoDbContext();

            var query = db.Operations
                .Include(o => o.Equipment)
                .Include(o => o.OperationType)
                .Include(o => o.OperationStatus)
                .Include(o => o.FromDepartment)
                .Include(o => o.ToDepartment)
                .Include(o => o.CreatedByNavigation)
                .Include(o => o.ConfirmedByNavigation)
                .AsNoTracking()
                .AsQueryable();

            // МОЛ видит только операции, затрагивающие его подразделение
            if (AppSession.IsMol)
            {
                var departmentId = AppSession.CurrentUser?.Employee?.DepartmentId;
                query = query.Where(o => departmentId != null &&
                    (o.FromDepartmentId == departmentId || o.ToDepartmentId == departmentId));
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var text = search.Trim().ToLower();
                query = query.Where(o =>
                    o.Equipment.InventoryNumber.ToLower().Contains(text) ||
                    o.Equipment.Name.ToLower().Contains(text));
            }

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

            if (typeId is int type)
            {
                query = query.Where(o => o.OperationTypeId == type);
            }

            if (statusId is int status)
            {
                query = query.Where(o => o.OperationStatusId == status);
            }

            var list = query
                .OrderByDescending(o => o.OperationDate)
                .ThenByDescending(o => o.Id)
                .ToList();

            Selected = null;
            Items = new ObservableCollection<Operation>(list);
        }
    }
}
