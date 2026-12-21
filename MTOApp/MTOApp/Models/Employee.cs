using System;
using System.Collections.Generic;

namespace MTOApp.Models;

public partial class Employee
{
    public int Id { get; set; }

    public string FullName { get; set; } = null!;

    public string Position { get; set; } = null!;

    public int DepartmentId { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<AppUser> AppUsers { get; set; } = new List<AppUser>();

    public virtual Department Department { get; set; } = null!;

    public virtual ICollection<Equipment> Equipment { get; set; } = new List<Equipment>();

    public virtual ICollection<Operation> OperationFromEmployees { get; set; } = new List<Operation>();

    public virtual ICollection<Operation> OperationToEmployees { get; set; } = new List<Operation>();
}
