using System;

namespace ITHelpDesk.ServiceDesk.Core.Entities;

public class ArticleFeedback
{
    public long ArticleFeedbackId { get; set; }
    public long KnowledgeArticleId { get; set; }
    public int? SubmittedByUserId { get; set; }
    public byte? Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime SubmittedUtc { get; set; }

    public KnowledgeArticle Article { get; set; } = null!;
    public User? SubmittedBy { get; set; }
}

