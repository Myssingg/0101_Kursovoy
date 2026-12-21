using System.Collections.ObjectModel;
using Microsoft.EntityFrameworkCore;
using MTOApp.Helpers;
using MTOApp.Models;

namespace MTOApp.ViewModels
{
    /// <summary>Пункт выпадающего списка фильтра: Id = null означает «все».</summary>
    public class FilterOption
    {
        public int? Id { get; init; }

        public string Name { get; init; } = string.Empty;
    }

    public class EquipmentViewModel : ObservableObject
    {
        private string _searchText = string.Empty;
        private FilterOption? _selectedType;
        private FilterOption? _selectedStatus;
        private Equipment? _selected;

        private ObservableCollection<Equipment> _items = new();

        public ObservableCollection<Equipment> Items
        {
            get => _items;
            private set => SetField(ref _items, value);
        }

        public ObservableCollection<FilterOption> TypeOptions { get; } = new();

        public ObservableCollection<FilterOption> StatusOptions { get; } = new();

        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetField(ref _searchText, value))
                {
                    Load();
                }
            }
        }

        public FilterOption? SelectedType
        {
            get => _selectedType;
            set
            {
                if (SetField(ref _selectedType, value))
                {
                    Load();
                }
            }
        }

        public FilterOption? SelectedStatus
        {
            get => _selectedStatus;
            set
            {
                if (SetField(ref _selectedStatus, value))
                {
                    Load();
                }
            }
        }

        public Equipment? Selected
        {
            get => _selected;
            set
            {
                if (SetField(ref _selected, value))
                {
                    OnPropertyChanged(nameof(HasSelection));
                }
            }
        }

        public bool HasSelection => Selected is not null;

        /// <summary>Заполняет выпадающие списки фильтров (один раз при открытии вкладки).</summary>
        public void Initialize()
        {
            using var db = new MtoDbContext();

            TypeOptions.Clear();
            TypeOptions.Add(new FilterOption { Id = null, Name = "Все виды" });
            foreach (var type in db.EquipmentTypes.AsNoTracking().Where(t => t.IsActive).OrderBy(t => t.Name))
            {
                TypeOptions.Add(new FilterOption { Id = type.Id, Name = type.Name });
            }

            StatusOptions.Clear();
            StatusOptions.Add(new FilterOption { Id = null, Name = "Все статусы" });
            foreach (var status in db.EquipmentStatuses.AsNoTracking()
                         .OrderBy(s => s.Id).Where(s => s.Name != "Списано"))
            {
                StatusOptions.Add(new FilterOption { Id = status.Id, Name = status.Name });
            }

            // отдельный пункт для просмотра списанного оборудования
            StatusOptions.Add(new FilterOption { Id = -1, Name = "Списанные (архив)" });

            _selectedType = TypeOptions[0];
            _selectedStatus = StatusOptions[0];
            OnPropertyChanged(nameof(SelectedType));
            OnPropertyChanged(nameof(SelectedStatus));
        }

        /// <summary>Загружает оборудование с учётом роли и фильтров.</summary>
        public void Load()
        {
            using var db = new MtoDbContext();

            var query = db.Equipment
                .Include(e => e.EquipmentType)
                .Include(e => e.EquipmentStatus)
                .Include(e => e.Department)
                .Include(e => e.ResponsibleEmployee)
                .AsNoTracking()
                .AsQueryable();

            // скрытые (мягко удалённые) записи в таблицу не попадают
            query = query.Where(e => e.IsActive);

            // Материально ответственное лицо видит только своё подразделение
            if (AppSession.IsMol)
            {
                var departmentId = AppSession.CurrentUser?.Employee?.DepartmentId;
                query = query.Where(e => departmentId != null && e.DepartmentId == departmentId);
            }

            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var text = SearchText.Trim().ToLower();
                query = query.Where(e =>
                    e.InventoryNumber.ToLower().Contains(text) ||
                    e.Name.ToLower().Contains(text));
            }

            if (SelectedType?.Id is int typeId)
            {
                query = query.Where(e => e.EquipmentTypeId == typeId);
            }

            var writtenOffId = db.EquipmentStatuses.AsNoTracking()
                .Where(s => s.Name == "Списано").Select(s => s.Id).FirstOrDefault();

            if (SelectedStatus?.Id is int statusId)
            {
                // -1 – «Списанные (архив)»
                query = statusId == -1
                    ? query.Where(e => e.EquipmentStatusId == writtenOffId)
                    : query.Where(e => e.EquipmentStatusId == statusId);
            }
            else
            {
                // по умолчанию списанное оборудование в рабочий реестр не попадает
                query = query.Where(e => e.EquipmentStatusId != writtenOffId);
            }

            var list = query.OrderBy(e => e.InventoryNumber).ToList();

            // замена коллекции целиком сбрасывает состояние выбора в DataGrid
            Items = new ObservableCollection<Equipment>(list);
            Selected = null;
        }
    }
}
