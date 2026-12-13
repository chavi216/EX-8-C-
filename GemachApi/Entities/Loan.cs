using System;
using System.Collections.Generic;

namespace GemachApi.Entities;

public partial class Loan
{
    public int LoanId { get; set; }

    public int MemberId { get; set; }

    public DateTime LoanDate { get; set; }

    public DateOnly DueDate { get; set; }

    public DateTime? ReturnedAt { get; set; }

    public decimal DepositPaid { get; set; }

    public string Status { get; set; } = null!;

    public byte[] RowVersion { get; set; } = null!;

    public virtual ICollection<ActivityLog> ActivityLogs { get; set; } = new List<ActivityLog>();

    public virtual ICollection<LoanItem> LoanItems { get; set; } = new List<LoanItem>();

    public virtual Member Member { get; set; } = null!;
}
