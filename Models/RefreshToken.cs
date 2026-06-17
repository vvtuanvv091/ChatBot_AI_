using System;
using System.Collections.Generic;

namespace ChatBot_AI.Models;

public partial class RefreshToken
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string Token { get; set; } = null!;

    public DateTime ExpiredAt { get; set; }

    public DateTime? CreatedAt { get; set; }

    public bool? Revoked { get; set; }

    public virtual User User { get; set; } = null!;
}
