using System;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class KnowledgeArticleAudit
{
    public long KnowledgeArticleAuditId { get; set; }
    public long KnowledgeArticleId { get; set; }
    public int ActionUserId { get; set; }
    public string ActionType { get; set; } = null!;
    public string? Notes { get; set; }
    public DateTime CreatedUtc { get; set; }

    public KnowledgeArticle Article { get; set; } = null!;
}

