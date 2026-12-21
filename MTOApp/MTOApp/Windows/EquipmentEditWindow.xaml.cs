using System.Globalization;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using MTOApp.Models;
using MTOApp.Helpers;

namespace MTOApp.Windows
{
    public partial class EquipmentEditWindow
    {
        private readonly int? _equipmentId;

        public EquipmentEditWindow(int? equipmentId = null)
        {
            InitializeComponent();

            _equipmentId = equipmentId;
            var isEdit = equipmentId.HasValue;

            Title = isEdit ? "Редактирование оборудования" : "Добавление оборудования";
            DialogTitleBar.Title = Title;

            Loaded += Window_Loaded;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            using var db = new MtoDbContext();

            TypeBox.ItemsSource = db.EquipmentTypes.AsNoTracking()
                .Where(x => x.IsActive).OrderBy(x => x.Name).ToList();
            SupplierBox.ItemsSource = db.Suppliers.AsNoTracking()
                .Where(x => x.IsActive).OrderBy(x => x.Name).ToList();

            if (_equipmentId is int id)
            {
                var equipment = db.Equipment.AsNoTracking().FirstOrDefault(x => x.Id == id);
                if (equipment is null)
                {
                    MessageBox.Show("Оборудование не найдено.", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    Close();
                    return;
                }

                InventoryBox.Text = equipment.InventoryNumber;
                NameBox.Text = equipment.Name;
                TypeBox.SelectedValue = equipment.EquipmentTypeId;
                ManufacturerBox.Text = equipment.Manufacturer ?? string.Empty;
                ModelBox.Text = equipment.Model ?? string.Empty;
                PurchaseDatePicker.SelectedDate = equipment.PurchaseDate?.ToDateTime(TimeOnly.MinValue);
                PriceBox.Text = equipment.Price.ToString("0.##", CultureInfo.CurrentCulture);
                SupplierBox.SelectedValue = equipment.SupplierId;
                NoteBox.Text = equipment.Note ?? string.Empty;
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Visibility = Visibility.Collapsed;
            if (!AppSession.IsSpecialist)
            {
                ShowError("Недостаточно прав.");
                return;
            }


            var inventoryNumber = InventoryBox.Text.Trim();
            var name = NameBox.Text.Trim();

            if (inventoryNumber.Length == 0)
            {
                ShowError("Укажите инвентарный номер.");
                return;
            }

            if (name.Length == 0)
            {
                ShowError("Укажите наименование.");
                return;
            }

            if (TypeBox.SelectedValue is not int typeId)
            {
                ShowError("Выберите вид оборудования.");
                return;
            }

            if (!decimal.TryParse(
                    PriceBox.Text.Trim().Replace(',', '.'),
                    NumberStyles.Any,
                    CultureInfo.InvariantCulture,
                    out var price) || price < 0)
            {
                ShowError("Стоимость должна быть неотрицательным числом.");
                return;
            }

            if (PurchaseDatePicker.SelectedDate is DateTime date && date.Date > DateTime.Today)
            {
                ShowError("Дата поступления не может быть позже сегодняшней.");
                return;
            }

            using var db = new MtoDbContext();

            if (db.Equipment.Any(x => x.InventoryNumber == inventoryNumber && x.Id != (_equipmentId ?? 0) && x.IsActive))
            {
                ShowError("Оборудование с таким инвентарным номером уже есть в базе.");
                return;
            }

            Equipment entity;
            if (_equipmentId is int id)
            {
                entity = db.Equipment.First(x => x.Id == id);
            }
            else
            {
                entity = new Equipment
                {
                    CreatedAt = DateTime.Now,
                    IsActive = true,
                    // новое оборудование поступает на склад; дальше состояние меняют операции
                    EquipmentStatusId = db.EquipmentStatuses.First(x => x.Name == "На складе").Id,
                };
                db.Equipment.Add(entity);
            }

            // Статус, подразделение и ответственный в карточке не меняются –
            // они изменяются только подтверждёнными операциями движения.
            entity.InventoryNumber = inventoryNumber;
            entity.Name = name;
            entity.EquipmentTypeId = typeId;
            entity.Manufacturer = EmptyToNull(ManufacturerBox.Text);
            entity.Model = EmptyToNull(ModelBox.Text);
            entity.PurchaseDate = PurchaseDatePicker.SelectedDate is DateTime selectedDate
                ? DateOnly.FromDateTime(selectedDate)
                : null;
            entity.Price = price;
            entity.SupplierId = SupplierBox.SelectedValue as int?;
            entity.Note = EmptyToNull(NoteBox.Text);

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
