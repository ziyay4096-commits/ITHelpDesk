using ITHelpDesk.ServiceDesk.Core.Entities;
using ITHelpDesk.ServiceDesk.Core.Services;
using ITHelpDesk.ServiceDesk.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.ServiceDesk.Infrastructure.Services;

public class KnowledgeBaseService : IKnowledgeBaseService
{
    private readonly ServiceDeskDbContext _context;

    public KnowledgeBaseService(ServiceDeskDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<KnowledgeArticle>> GetArticlesAsync(string? category = null, CancellationToken cancellationToken = default)
    {
        var query = _context.KnowledgeArticles
            .AsNoTracking()
            .Include(ka => ka.Owner)
            .OrderByDescending(ka => ka.PublishedUtc ?? ka.CreatedUtc)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(ka => ka.Category == category);
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<KnowledgeArticle?> GetArticleAsync(long articleId, CancellationToken cancellationToken = default)
    {
        return await _context.KnowledgeArticles
            .AsNoTracking()
            .Include(ka => ka.Owner)
            .Include(ka => ka.Feedback)
                .ThenInclude(f => f.SubmittedBy)
            .Include(ka => ka.AuditLog.OrderByDescending(a => a.CreatedUtc))
            .FirstOrDefaultAsync(ka => ka.KnowledgeArticleId == articleId, cancellationToken);
    }

    public async Task<KnowledgeArticle> CreateArticleAsync(KnowledgeArticle article, int createdByUserId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(article.ArticleNumber))
        {
            article.ArticleNumber = await GenerateArticleNumber(cancellationToken);
        }

        var utcNow = DateTime.UtcNow;
        article.Status = KnowledgeArticleStatus.Draft;
        article.PublishRequestedUtc = null;
        article.ApprovedByUserId = null;
        article.ApprovedUtc = null;
        article.PublishedUtc = null;
        article.CreatedUtc = utcNow;
        article.UpdatedUtc = utcNow;

        await _context.KnowledgeArticles.AddAsync(article, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        await AddAuditAsync(article.KnowledgeArticleId, createdByUserId, "Created", null, cancellationToken);
        return article;
    }

    public async Task<KnowledgeArticle> UpdateArticleAsync(long articleId, KnowledgeArticle input, int updatedByUserId, CancellationToken cancellationToken = default)
    {
        var existing = await _context.KnowledgeArticles.FirstOrDefaultAsync(ka => ka.KnowledgeArticleId == articleId, cancellationToken);
        if (existing is null)
        {
            throw new InvalidOperationException($"Knowledge article {articleId} bulunamadı.");
        }

        if (existing.Status is KnowledgeArticleStatus.PendingReview or KnowledgeArticleStatus.Published)
        {
            throw new InvalidOperationException("Published or pending articles must be retracted before editing.");
        }

        existing.Title = input.Title;
        existing.Content = input.Content;
        existing.Summary = input.Summary;
        existing.Category = input.Category;
        existing.Tags = input.Tags;
        existing.OwnerUserId = input.OwnerUserId;
        existing.UpdatedUtc = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
        await AddAuditAsync(existing.KnowledgeArticleId, updatedByUserId, "Updated", null, cancellationToken);
        return existing;
    }

    public async Task<KnowledgeArticle> SubmitForReviewAsync(long articleId, int userId, string? notes, CancellationToken cancellationToken = default)
    {
        var article = await _context.KnowledgeArticles.FirstOrDefaultAsync(ka => ka.KnowledgeArticleId == articleId, cancellationToken)
            ?? throw new InvalidOperationException($"Knowledge article {articleId} bulunamadı.");

        if (article.Status == KnowledgeArticleStatus.Published)
        {
            throw new InvalidOperationException("Article is already published.");
        }

        article.Status = KnowledgeArticleStatus.PendingReview;
        article.PublishRequestedUtc = DateTime.UtcNow;
        article.UpdatedUtc = article.PublishRequestedUtc.Value;

        await _context.SaveChangesAsync(cancellationToken);
        await AddAuditAsync(article.KnowledgeArticleId, userId, "SubmittedForReview", notes, cancellationToken);
        return article;
    }

    public async Task<KnowledgeArticle> PublishArticleAsync(long articleId, int approverUserId, string? notes, CancellationToken cancellationToken = default)
    {
        var article = await _context.KnowledgeArticles.FirstOrDefaultAsync(ka => ka.KnowledgeArticleId == articleId, cancellationToken)
            ?? throw new InvalidOperationException($"Knowledge article {articleId} bulunamadı.");

        if (article.Status != KnowledgeArticleStatus.PendingReview)
        {
            throw new InvalidOperationException("Only articles pending review can be published.");
        }

        article.Status = KnowledgeArticleStatus.Published;
        article.ApprovedByUserId = approverUserId;
        article.ApprovedUtc = DateTime.UtcNow;
        article.PublishedUtc = article.ApprovedUtc;
        article.UpdatedUtc = article.ApprovedUtc.Value;

        await _context.SaveChangesAsync(cancellationToken);
        await AddAuditAsync(article.KnowledgeArticleId, approverUserId, "Published", notes, cancellationToken);
        return article;
    }

    public async Task<KnowledgeArticle> RejectArticleAsync(long articleId, int approverUserId, string? notes, CancellationToken cancellationToken = default)
    {
        var article = await _context.KnowledgeArticles.FirstOrDefaultAsync(ka => ka.KnowledgeArticleId == articleId, cancellationToken)
            ?? throw new InvalidOperationException($"Knowledge article {articleId} bulunamadı.");

        if (article.Status != KnowledgeArticleStatus.PendingReview)
        {
            throw new InvalidOperationException("Only articles pending review can be rejected.");
        }

        article.Status = KnowledgeArticleStatus.Rejected;
        article.ApprovedByUserId = approverUserId;
        article.ApprovedUtc = DateTime.UtcNow;
        article.PublishedUtc = null;
        article.UpdatedUtc = article.ApprovedUtc.Value;

        await _context.SaveChangesAsync(cancellationToken);
        await AddAuditAsync(article.KnowledgeArticleId, approverUserId, "Rejected", notes, cancellationToken);
        return article;
    }

    public async Task<IReadOnlyList<KnowledgeArticleAudit>> GetAuditAsync(long articleId, CancellationToken cancellationToken = default)
    {
        return await _context.KnowledgeArticleAudits
            .AsNoTracking()
            .Where(a => a.KnowledgeArticleId == articleId)
            .OrderByDescending(a => a.CreatedUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<ArticleFeedback> AddFeedbackAsync(long articleId, ArticleFeedback feedback, CancellationToken cancellationToken = default)
    {
        feedback.KnowledgeArticleId = articleId;
        feedback.SubmittedUtc = DateTime.UtcNow;

        await _context.ArticleFeedback.AddAsync(feedback, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return feedback;
    }

    private async Task<string> GenerateArticleNumber(CancellationToken cancellationToken)
    {
        var prefix = $"KA-{DateTime.UtcNow:yyyyMMdd}";
        var latest = await _context.KnowledgeArticles
            .Where(ka => ka.ArticleNumber.StartsWith(prefix))
            .OrderByDescending(ka => ka.ArticleNumber)
            .Select(ka => ka.ArticleNumber)
            .FirstOrDefaultAsync(cancellationToken);

        var sequence = 1;
        if (!string.IsNullOrEmpty(latest) && int.TryParse(latest[(prefix.Length + 1)..], out var parsed))
        {
            sequence = parsed + 1;
        }

        return $"{prefix}-{sequence:0000}";
    }

    private async Task AddAuditAsync(long articleId, int userId, string actionType, string? notes, CancellationToken cancellationToken)
    {
        var audit = new KnowledgeArticleAudit
        {
            KnowledgeArticleId = articleId,
            ActionUserId = userId,
            ActionType = actionType,
            Notes = notes,
            CreatedUtc = DateTime.UtcNow
        };

        await _context.KnowledgeArticleAudits.AddAsync(audit, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }
}

