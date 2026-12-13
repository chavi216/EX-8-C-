using System;
using System.Collections.Generic;

namespace GemachApi.Entities;

public partial class Member
{
    public int MemberId { get; set; }

    public string FullName { get; set; } = null!;

    public string Phone { get; set; } = null!;

    public string City { get; set; } = null!;

    public bool IsBlocked { get; set; }

    public DateOnly JoinedAt { get; set; }

    public virtual ICollection<Loan> Loans { get; set; } = new List<Loan>();
}
