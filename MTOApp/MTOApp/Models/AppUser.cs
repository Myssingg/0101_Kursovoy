using System;
using System.Collections.Generic;

namespace MTOApp.Models;

public partial class AppUser
{
    public int Id { get; set; }

    public string Login { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public string PasswordSalt { get; set; } = null!;

    public string FullName { get; set; } = null!;

    public int RoleId { get; set; }

    public int? EmployeeId { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Employee? Employee { get; set; }

    public virtual ICollection<Operation> OperationConfirmedByNavigations { get; set; } = new List<Operation>();

    public virtual ICollection<Operation> OperationCreatedByNavigations { get; set; } = new List<Operation>();

    public virtual Role Role { get; set; } = null!;
}
