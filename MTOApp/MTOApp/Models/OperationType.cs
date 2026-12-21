using System;
using System.Collections.Generic;

namespace MTOApp.Models;

public partial class OperationType
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public virtual ICollection<Operation> Operations { get; set; } = new List<Operation>();
}
