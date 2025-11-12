using ITHelpDesk.ServiceDesk.Core.Entities;

namespace ITHelpDesk.ServiceDesk.Core.Services;

public interface IKnowledgeBaseService
{
    Task<IReadOnlyList<KnowledgeArticle>> GetArticlesAsync(string? category = null, CancellationToken cancellationToken = default);
    Task<KnowledgeArticle?> GetArticleAsync(long articleId, CancellationToken cancellationToken = default);
    Task<KnowledgeArticle> CreateArticleAsync(KnowledgeArticle article, int createdByUserId, CancellationToken cancellationToken = default);
    Task<KnowledgeArticle> UpdateArticleAsync(long articleId, KnowledgeArticle input, int updatedByUserId, CancellationToken cancellationToken = default);
    Task<KnowledgeArticle> SubmitForReviewAsync(long articleId, int userId, string? notes, CancellationToken cancellationToken = default);
    Task<KnowledgeArticle> PublishArticleAsync(long articleId, int approverUserId, string? notes, CancellationToken cancellationToken = default);
    Task<KnowledgeArticle> RejectArticleAsync(long articleId, int approverUserId, string? notes, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<KnowledgeArticleAudit>> GetAuditAsync(long articleId, CancellationToken cancellationToken = default);
    Task<ArticleFeedback> AddFeedbackAsync(long articleId, ArticleFeedback feedback, CancellationToken cancellationToken = default);
}

