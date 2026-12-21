using Microsoft.EntityFrameworkCore;
using MTOApp.Models;

namespace MTOApp.Services
{
    /// <summary>
    /// Подтверждение и отклонение операций движения оборудования.
    /// При подтверждении изменяются состояние, подразделение и ответственный.
    /// </summary>
    public class OperationService
    {
        public string? Confirm(int operationId, int userId)
        {
            using var db = new MtoDbContext();

            var user = db.AppUsers.Include(u => u.Employee).FirstOrDefault(u => u.Id == userId);
            if (user is null || user.RoleId != 2)
            {
                return "Недостаточно прав для подтверждения операции.";
            }

            var operation = db.Operations
                .Include(o => o.OperationType)
                .FirstOrDefault(o => o.Id == operationId);

            if (operation is null)
            {
                return "Операция не найдена.";
            }

            if (operation.OperationStatusId != 1)
            {
                return "Операция уже обработана.";
            }

            var departmentId = user.Employee?.DepartmentId;
            if (departmentId is null)
            {
                return "Учётная запись материально ответственного лица не привязана к подразделению.";
            }

            // МОЛ подтверждает только операции своего подразделения
            if (operation.FromDepartmentId != departmentId && operation.ToDepartmentId != departmentId)
            {
                return "Операция не относится к вашему подразделению.";
            }

            var equipment = db.Equipment.FirstOrDefault(e => e.Id == operation.EquipmentId);
            if (equipment is null)
            {
                return "Оборудование не найдено.";
            }

            var statuses = db.EquipmentStatuses.ToDictionary(s => s.Name, s => s.Id);

            var currentStatus = db.EquipmentStatuses.First(s => s.Id == equipment.EquipmentStatusId).Name;
            var typeName = operation.OperationType.Name;

            var statusError = CheckStatus(typeName, currentStatus);
            if (statusError is not null)
            {
                return statusError;
            }

            operation.OperationStatusId = 2; // Подтверждена
            operation.ConfirmedBy = userId;
            operation.ConfirmedAt = DateTime.Now;

            switch (operation.OperationType.Name)
            {
                case "Выдача":
                    equipment.DepartmentId = operation.ToDepartmentId;
                    equipment.ResponsibleEmployeeId = operation.ToEmployeeId;
                    if (statuses.TryGetValue("В эксплуатации", out var inUseId))
                    {
                        equipment.EquipmentStatusId = inUseId;
                    }
                    break;

                case "Возврат":
                    equipment.DepartmentId = null;
                    equipment.ResponsibleEmployeeId = null;
                    if (statuses.TryGetValue("На складе", out var inStockId))
                    {
                        equipment.EquipmentStatusId = inStockId;
                    }
                    break;

                case "Перемещение":
                    equipment.DepartmentId = operation.ToDepartmentId;
                    equipment.ResponsibleEmployeeId = operation.ToEmployeeId;
                    break;

                case "Списание":
                    equipment.DepartmentId = null;
                    equipment.ResponsibleEmployeeId = null;
                    if (statuses.TryGetValue("Списано", out var writtenOffId))
                    {
                        equipment.EquipmentStatusId = writtenOffId;
                    }
                    break;
            }

            db.SaveChanges();
            return null;
        }

        /// <summary>Проверка допустимости операции для текущего состояния оборудования.</summary>
        private static string? CheckStatus(string typeName, string currentStatus)
        {
            return typeName switch
            {
                "Поступление" when currentStatus != "На складе" =>
                    "Поступление допустимо только для оборудования на складе.",
                "Выдача" when currentStatus != "На складе" =>
                    "Выдача допустима только для оборудования на складе.",
                "Возврат" when currentStatus != "В эксплуатации" =>
                    "Возврат допустим только для оборудования в эксплуатации.",
                "Перемещение" when currentStatus != "В эксплуатации" =>
                    "Перемещение допустимо только для оборудования в эксплуатации.",
                "Списание" when currentStatus == "Списано" =>
                    "Оборудование уже списано.",
                _ => null,
            };
        }

        public string? Reject(int operationId, int userId)
        {
            using var db = new MtoDbContext();

            var user = db.AppUsers.Include(u => u.Employee).FirstOrDefault(u => u.Id == userId);
            if (user is null || user.RoleId != 2)
            {
                return "Недостаточно прав для отклонения операции.";
            }

            var operation = db.Operations.FirstOrDefault(o => o.Id == operationId);
            if (operation is null)
            {
                return "Операция не найдена.";
            }

            if (operation.OperationStatusId != 1)
            {
                return "Операция уже обработана.";
            }

            var departmentId = user.Employee?.DepartmentId;
            if (departmentId is null ||
                (operation.FromDepartmentId != departmentId && operation.ToDepartmentId != departmentId))
            {
                return "Операция не относится к вашему подразделению.";
            }

            operation.OperationStatusId = 3; // Отклонена
            operation.ConfirmedBy = userId;
            operation.ConfirmedAt = DateTime.Now;

            db.SaveChanges();
            return null;
        }
    }
}
