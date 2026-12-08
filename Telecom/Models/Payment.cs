using System;
using System.Collections.Generic;

namespace Telecom.Models;

public partial class Payment
{
    public int PaymentId { get; set; }

    public int BillId { get; set; }

    public DateTime? PaymentDate { get; set; }

    public decimal AmountPaid { get; set; }

    public string? PaymentMethod { get; set; }

    public int CollectedByEmployeeId { get; set; }

    public virtual Bill Bill { get; set; } = null!;

    public virtual Employee CollectedByEmployee { get; set; } = null!;
}
