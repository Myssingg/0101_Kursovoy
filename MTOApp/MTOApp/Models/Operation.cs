using System;
using System.Collections.Generic;

namespace MTOApp.Models;

public partial class Operation
{
    public int Id { get; set; }

    public int EquipmentId { get; set; }

    public int OperationTypeId { get; set; }

    public int OperationStatusId { get; set; }

    public DateOnly OperationDate { get; set; }

    public string? DocumentNumber { get; set; }

    public DateOnly? DocumentDate { get; set; }

    public int? FromDepartmentId { get; set; }

    public int? FromEmployeeId { get; set; }

    public int? ToDepartmentId { get; set; }

    public int? ToEmployeeId { get; set; }

    public int? SupplierId { get; set; }

    public string? Note { get; set; }

    public int CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; }

    public int? ConfirmedBy { get; set; }

    public DateTime? ConfirmedAt { get; set; }

    public virtual AppUser? ConfirmedByNavigation { get; set; }

    public virtual AppUser CreatedByNavigation { get; set; } = null!;

    public virtual Equipment Equipment { get; set; } = null!;

    public virtual Department? FromDepartment { get; set; }

    public virtual Employee? FromEmployee { get; set; }

    public virtual OperationStatus OperationStatus { get; set; } = null!;

    public virtual OperationType OperationType { get; set; } = null!;

    public virtual Supplier? Supplier { get; set; }

    public virtual Department? ToDepartment { get; set; }

    public virtual Employee? ToEmployee { get; set; }
}
