using System;
using System.Collections.Generic;

namespace MTOApp.Models;

public partial class Department
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<Employee> Employees { get; set; } = new List<Employee>();

    public virtual ICollection<Equipment> Equipment { get; set; } = new List<Equipment>();

    public virtual ICollection<Operation> OperationFromDepartments { get; set; } = new List<Operation>();

    public virtual ICollection<Operation> OperationToDepartments { get; set; } = new List<Operation>();
}
