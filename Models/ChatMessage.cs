using System;
using System.Collections.Generic;

namespace ChatBot_AI.Models;

public partial class ChatMessage
{
    public Guid Id { get; set; }

    public Guid SessionId { get; set; }

    public string Sender { get; set; } = null!;

    public string Message { get; set; } = null!;

    public string? Model { get; set; }

    public int? Token { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual ChatSession Session { get; set; } = null!;
}
