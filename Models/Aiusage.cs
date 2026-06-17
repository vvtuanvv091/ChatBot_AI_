using System;
using System.Collections.Generic;

namespace ChatBot_AI.Models;

public partial class Aiusage
{
    public Guid Id { get; set; }

    public Guid? UserId { get; set; }

    public int? TotalRequest { get; set; }

    public int? TotalToken { get; set; }

    public DateTime? LastUsed { get; set; }

    public virtual User? User { get; set; }
}
