using System;
using System.Collections.Generic;

namespace Telecom.Models;

public partial class Plan
{
    public int PlanId { get; set; }

    public string PlanName { get; set; } = null!;

    public string ConnectionType { get; set; } = null!;

    public string PlanType { get; set; } = null!;

    public int ValidityMonths { get; set; }

    public decimal RentalCharge { get; set; }

    public decimal SecurityDeposit { get; set; }

    public decimal? CallRatePerMin { get; set; }

    public decimal? StdratePerMin { get; set; }

    public decimal? MobileMsgRatePerMin { get; set; }

    public virtual ICollection<Connection> Connections { get; set; } = new List<Connection>();

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
}
