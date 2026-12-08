using System;
using System.Collections.Generic;

namespace Telecom.Models;

public partial class CustomerFeedback
{
    public int FeedbackId { get; set; }

    public int CustomerId { get; set; }

    public string Subject { get; set; } = null!;

    public string Message { get; set; } = null!;

    public DateTime? SubmittedDate { get; set; }

    public virtual Customer Customer { get; set; } = null!;
}
