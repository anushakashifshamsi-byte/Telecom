using System;
using System.Collections.Generic;

namespace Telecom.Models;

public partial class Connection
{
    public int ConnectionId { get; set; }

    public string AccountId { get; set; } = null!;

    public int OrderId { get; set; }

    public int CustomerId { get; set; }

    public int PlanId { get; set; }

    public int? ProductId { get; set; }

    public string? Status { get; set; }

    public DateTime? ActivationDate { get; set; }

    public virtual ICollection<Bill> Bills { get; set; } = new List<Bill>();

    public virtual Customer Customer { get; set; } = null!;

    public virtual Order Order { get; set; } = null!;

    public virtual Plan Plan { get; set; } = null!;

    public virtual Product? Product { get; set; }
}
