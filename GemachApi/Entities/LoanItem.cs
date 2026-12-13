using System;
using System.Collections.Generic;

namespace GemachApi.Entities;

public partial class LoanItem
{
    public int LoanId { get; set; }

    public int ItemId { get; set; }

    public int Quantity { get; set; }

    public virtual Item Item { get; set; } = null!;

    public virtual Loan Loan { get; set; } = null!;
}
