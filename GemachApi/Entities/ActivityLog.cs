using System;
using System.Collections.Generic;

namespace GemachApi.Entities;

public partial class ActivityLog
{
    public int LogId { get; set; }

    public int? LoanId { get; set; }

    public string EventType { get; set; } = null!;

    public string? Details { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Loan? Loan { get; set; }
}
