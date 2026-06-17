using System;
using System.Collections.Generic;

namespace ChatBot_AI.Models;

public partial class DocumentChunk
{
    public Guid Id { get; set; }

    public Guid DocumentId { get; set; }

    public int ChunkNumber { get; set; }

    public string Content { get; set; } = null!;

    public string? Embedding { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual Document Document { get; set; } = null!;
}
