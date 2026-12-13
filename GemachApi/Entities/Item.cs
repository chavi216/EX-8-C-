using System;
using System.Collections.Generic;

namespace GemachApi.Entities;

public partial class Item
{
    public int ItemId { get; set; }

    public string Name { get; set; } = null!;

    public string Category { get; set; } = null!;

    public int TotalQuantity { get; set; }

    public int AvailableQuantity { get; set; }

    public decimal DepositPerUnit { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual ICollection<LoanItem> LoanItems { get; set; } = new List<LoanItem>();
}
