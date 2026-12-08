using System;
using System.Collections.Generic;

namespace Telecom.Models;

public partial class Bill
{
    public int BillId { get; set; }

    public int ConnectionId { get; set; }

    public DateOnly BillingPeriodStart { get; set; }

    public DateOnly BillingPeriodEnd { get; set; }

    public decimal BaseRental { get; set; }

    public decimal? CallUsageCharges { get; set; }

    public decimal? ReplacementCharges { get; set; }

    public decimal? AppliedDiscount { get; set; }

    public decimal? SubTotal { get; set; }

    public decimal? ServiceTax { get; set; }

    public decimal? TotalAmount { get; set; }

    public DateOnly DueDate { get; set; }

    public string? BillingStatus { get; set; }

    public virtual Connection Connection { get; set; } = null!;

    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
