using System;
using System.Collections.Generic;

namespace Telecom.Models;

public partial class Order
{
    public int OrderId { get; set; }

    public string CustomOrderId { get; set; } = null!;

    public int CustomerId { get; set; }

    public int StoreId { get; set; }

    public int PlanId { get; set; }

    public string ConnectionType { get; set; } = null!;

    public DateTime? OrderDate { get; set; }

    public string? FeasibilityStatus { get; set; }

    public string? OrderStatus { get; set; }

    public int? AssignedTechId { get; set; }

    public virtual Employee? AssignedTech { get; set; }

    public virtual Connection? Connection { get; set; }

    public virtual Customer Customer { get; set; } = null!;

    public virtual Plan Plan { get; set; } = null!;

    public virtual RetailStore Store { get; set; } = null!;
}
