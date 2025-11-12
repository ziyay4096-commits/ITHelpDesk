using System;
using System.Collections.Generic;

namespace ITHelpDesk.ServiceDesk.Api.Dtos;

public record KnowledgeArticleSummaryDto
{
    public long KnowledgeArticleId { get; init; }
    public string ArticleNumber { get; init; } = null!;
    public string Title { get; init; } = null!;
    public string Status { get; init; } = null!;
    public string? Category { get; init; }
    public DateTime CreatedUtc { get; init; }
    public DateTime? PublishRequestedUtc { get; init; }
    public DateTime? PublishedUtc { get; init; }
}

public record KnowledgeArticleDetailDto : KnowledgeArticleSummaryDto
{
    public string Content { get; init; } = null!;
    public string? Summary { get; init; }
    public string? Tags { get; init; }
    public int? OwnerUserId { get; init; }
    public string? OwnerName { get; init; }
    public int? ApprovedByUserId { get; init; }
    public DateTime? ApprovedUtc { get; init; }
    public IReadOnlyList<ArticleFeedbackDto> Feedback { get; init; } = Array.Empty<ArticleFeedbackDto>();
    public IReadOnlyList<KnowledgeArticleAuditDto> Audit { get; init; } = Array.Empty<KnowledgeArticleAuditDto>();
}

public record ArticleFeedbackDto
{
    public long ArticleFeedbackId { get; init; }
    public byte? Rating { get; init; }
    public string? Comment { get; init; }
    public DateTime SubmittedUtc { get; init; }
    public int? SubmittedByUserId { get; init; }
    public string? SubmittedBy { get; init; }
}

public record CreateKnowledgeArticleRequest
{
    public string? ArticleNumber { get; init; }
    public string Title { get; init; } = null!;
    public string Content { get; init; } = null!;
    public string? Summary { get; init; }
    public string? Category { get; init; }
    public string? Tags { get; init; }
    public int? OwnerUserId { get; init; }
    public int CreatedByUserId { get; init; }
}

public record UpdateKnowledgeArticleRequest : CreateKnowledgeArticleRequest
{
    public int UpdatedByUserId { get; init; }
}

public record KnowledgeArticleApprovalRequest
{
    public int UserId { get; init; }
    public string? Notes { get; init; }
}

public record AddArticleFeedbackRequest
{
    public int? SubmittedByUserId { get; init; }
    public byte? Rating { get; init; }
    public string? Comment { get; init; }
}

public record KnowledgeArticleAuditDto
{
    public long KnowledgeArticleAuditId { get; init; }
    public int ActionUserId { get; init; }
    public string ActionType { get; init; } = null!;
    public string? Notes { get; init; }
    public DateTime CreatedUtc { get; init; }
}

