using System;
using System.Collections.Generic;

namespace MTOApp.Models;

public partial class Equipment
{
    public int Id { get; set; }

    public string InventoryNumber { get; set; } = null!;

    public string Name { get; set; } = null!;

    public int EquipmentTypeId { get; set; }

    public string? Manufacturer { get; set; }

    public string? Model { get; set; }

    public DateOnly? PurchaseDate { get; set; }

    public decimal Price { get; set; }

    public int EquipmentStatusId { get; set; }

    public int? DepartmentId { get; set; }

    public int? ResponsibleEmployeeId { get; set; }

    public int? SupplierId { get; set; }

    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; }

    public bool IsActive { get; set; }

    public virtual Department? Department { get; set; }

    public virtual EquipmentStatus EquipmentStatus { get; set; } = null!;

    public virtual EquipmentType EquipmentType { get; set; } = null!;

    public virtual ICollection<Operation> Operations { get; set; } = new List<Operation>();

    public virtual Employee? ResponsibleEmployee { get; set; }

    public virtual Supplier? Supplier { get; set; }
}
