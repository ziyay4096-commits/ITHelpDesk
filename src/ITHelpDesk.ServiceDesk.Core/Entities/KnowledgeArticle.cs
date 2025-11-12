using System;
using System.Collections.Generic;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class KnowledgeArticle
{
    public long KnowledgeArticleId { get; set; }
    public string ArticleNumber { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string Content { get; set; } = null!;
    public string? Summary { get; set; }
    public string? Category { get; set; }
    public string? Tags { get; set; }
    public string Status { get; set; } = KnowledgeArticleStatus.Draft;
    public int? OwnerUserId { get; set; }
    public DateTime? PublishRequestedUtc { get; set; }
    public int? ApprovedByUserId { get; set; }
    public DateTime? ApprovedUtc { get; set; }
    public DateTime? PublishedUtc { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime UpdatedUtc { get; set; }

    public User? Owner { get; set; }
    public ICollection<ArticleFeedback> Feedback { get; set; } = new List<ArticleFeedback>();
    public ICollection<KnowledgeArticleAudit> AuditLog { get; set; } = new List<KnowledgeArticleAudit>();
}

