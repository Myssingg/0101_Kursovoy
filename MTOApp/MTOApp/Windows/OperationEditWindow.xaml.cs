using System.Windows;
using Microsoft.EntityFrameworkCore;
using MTOApp.Helpers;
using MTOApp.Models;

namespace MTOApp.Windows
{
    public partial class OperationEditWindow
    {
        public OperationEditWindow()
        {
            InitializeComponent();
            Loaded += Window_Loaded;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            using var db = new MtoDbContext();

            var writtenOffId = db.EquipmentStatuses.AsNoTracking()
                .FirstOrDefault(s => s.Name == "Списано")?.Id ?? 0;

            var equipment = db.Equipment.AsNoTracking()
                .Where(x => x.IsActive && x.EquipmentStatusId != writtenOffId)
                .OrderBy(x => x.InventoryNumber)
                .Select(x => new { x.Id, Display = x.InventoryNumber + " – " + x.Name })
                .ToList();

            EquipmentBox.ItemsSource = equipment;
            TypeBox.ItemsSource = db.OperationTypes.AsNoTracking().OrderBy(x => x.Id).ToList();
            DepartmentBox.ItemsSource = db.Departments.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).ToList();
            EmployeeBox.ItemsSource = db.Employees.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.FullName).ToList();
            SupplierBox.ItemsSource = db.Suppliers.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).ToList();

            OperationDatePicker.SelectedDate = DateTime.Today;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Visibility = Visibility.Collapsed;
            if (!AppSession.IsSpecialist)
            {
                ShowError("Недостаточно прав.");
                return;
            }


            if (EquipmentBox.SelectedValue is not int equipmentId)
            {
                ShowError("Выберите оборудование.");
                return;
            }

            if (TypeBox.SelectedItem is not OperationType type)
            {
                ShowError("Выберите тип операции.");
                return;
            }

            if (OperationDatePicker.SelectedDate is not DateTime operationDate)
            {
                ShowError("Укажите дату операции.");
                return;
            }

            if (operationDate.Date > DateTime.Today)
            {
                ShowError("Дата операции не может быть позже сегодняшней.");
                return;
            }

            if (DocumentDatePicker.SelectedDate is DateTime documentDate && documentDate.Date > DateTime.Today)
            {
                ShowError("Дата документа не может быть позже сегодняшней.");
                return;
            }

            var needsDestination = type.Name is "Выдача" or "Перемещение";
            if (needsDestination && DepartmentBox.SelectedValue is not int)
            {
                ShowError("Для выдачи и перемещения укажите подразделение, куда передаётся оборудование.");
                return;
            }

            if (needsDestination && EmployeeBox.SelectedValue is not int)
            {
                ShowError("Для выдачи и перемещения укажите ответственное лицо.");
                return;
            }

            using var db = new MtoDbContext();

            var equipmentEntity = db.Equipment.FirstOrDefault(x => x.Id == equipmentId);
            if (equipmentEntity is null)
            {
                ShowError("Оборудование не найдено.");
                return;
            }

            var writtenOffId = db.EquipmentStatuses.First(x => x.Name == "Списано").Id;
            if (equipmentEntity.EquipmentStatusId == writtenOffId)
            {
                ShowError("Оборудование списано: операции по нему не выполняются.");
                return;
            }

            if (db.Operations.Any(o => o.EquipmentId == equipmentId && o.OperationStatusId == 1))
            {
                ShowError("По этому оборудованию уже есть операция, ожидающая подтверждения. "
                          + "Дождитесь её рассмотрения.");
                return;
            }

            var statusName = db.EquipmentStatuses.First(x => x.Id == equipmentEntity.EquipmentStatusId).Name;

            var statusError = type.Name switch
            {
                "Поступление" when statusName != "На складе" =>
                    "Поступление оформляется только для оборудования на складе.",
                "Выдача" when statusName != "На складе" =>
                    "Выдача оформляется только для оборудования на складе.",
                "Возврат" when statusName != "В эксплуатации" =>
                    "Возврат оформляется только для оборудования в эксплуатации.",
                "Перемещение" when statusName != "В эксплуатации" =>
                    "Перемещение оформляется только для оборудования в эксплуатации.",
                "Списание" when statusName == "Списано" =>
                    "Оборудование уже списано.",
                _ => null,
            };

            if (statusError is not null)
            {
                ShowError(statusError);
                return;
            }

            if (type.Name == "Поступление" && db.Operations.Any(o =>
                    o.EquipmentId == equipmentId &&
                    o.OperationTypeId == type.Id &&
                    o.OperationStatusId != 3))
            {
                ShowError("По этому оборудованию уже зарегистрировано поступление.");
                return;
            }

            var pendingStatusId = db.OperationStatuses.First(x => x.Name == "Ожидает подтверждения").Id;
            var confirmedStatusId = db.OperationStatuses.First(x => x.Name == "Подтверждена").Id;

            // Поступление не связано с передачей между подразделениями:
            // его оформляет специалист, и оно сразу считается подтверждённым.
            var isReceipt = type.Name == "Поступление";

            var operation = new Operation
            {
                EquipmentId = equipmentId,
                OperationTypeId = type.Id,
                OperationStatusId = isReceipt ? confirmedStatusId : pendingStatusId,
                OperationDate = DateOnly.FromDateTime(operationDate),
                DocumentNumber = EmptyToNull(DocumentNumberBox.Text),
                DocumentDate = DocumentDatePicker.SelectedDate is DateTime selectedDate
                    ? DateOnly.FromDateTime(selectedDate)
                    : null,
                FromDepartmentId = equipmentEntity.DepartmentId,
                FromEmployeeId = equipmentEntity.ResponsibleEmployeeId,
                ToDepartmentId = needsDestination ? DepartmentBox.SelectedValue as int? : null,
                ToEmployeeId = needsDestination ? EmployeeBox.SelectedValue as int? : null,
                SupplierId = type.Name == "Поступление" ? SupplierBox.SelectedValue as int? : null,
                Note = EmptyToNull(NoteBox.Text),
                CreatedBy = AppSession.CurrentUser!.Id,
                CreatedAt = DateTime.Now,
                ConfirmedBy = isReceipt ? AppSession.CurrentUser!.Id : null,
                ConfirmedAt = isReceipt ? DateTime.Now : null,
            };

            db.Operations.Add(operation);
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
