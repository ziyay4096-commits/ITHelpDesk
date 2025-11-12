using AutoMapper;
using ITHelpDesk.ServiceDesk.Api.Dtos;
using ITHelpDesk.ServiceDesk.Core.Entities;
using ITHelpDesk.ServiceDesk.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.ServiceDesk.Api.Controllers;

[ApiController]
[Route("api/knowledge-articles")]
public class KnowledgeArticlesController : ControllerBase
{
    private readonly IKnowledgeBaseService _knowledgeService;
    private readonly IMapper _mapper;

    public KnowledgeArticlesController(IKnowledgeBaseService knowledgeService, IMapper mapper)
    {
        _knowledgeService = knowledgeService;
        _mapper = mapper;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<KnowledgeArticleSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetArticles([FromQuery] string? category, CancellationToken cancellationToken)
    {
        var articles = await _knowledgeService.GetArticlesAsync(category, cancellationToken);
        return Ok(_mapper.Map<IEnumerable<KnowledgeArticleSummaryDto>>(articles));
    }

    [HttpGet("{articleId:long}")]
    [ProducesResponseType(typeof(KnowledgeArticleDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetArticle(long articleId, CancellationToken cancellationToken)
    {
        var article = await _knowledgeService.GetArticleAsync(articleId, cancellationToken);
        if (article is null)
        {
            return NotFound();
        }

        return Ok(_mapper.Map<KnowledgeArticleDetailDto>(article));
    }

    [HttpPost]
    [ProducesResponseType(typeof(KnowledgeArticleDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateArticle([FromBody] CreateKnowledgeArticleRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var entity = _mapper.Map<KnowledgeArticle>(request);
        var created = await _knowledgeService.CreateArticleAsync(entity, request.CreatedByUserId, cancellationToken);
        return CreatedAtAction(nameof(GetArticle), new { articleId = created.KnowledgeArticleId }, _mapper.Map<KnowledgeArticleDetailDto>(created));
    }

    [HttpPut("{articleId:long}")]
    [ProducesResponseType(typeof(KnowledgeArticleDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateArticle(long articleId, [FromBody] UpdateKnowledgeArticleRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var entity = _mapper.Map<KnowledgeArticle>(request);
        try
        {
            var updated = await _knowledgeService.UpdateArticleAsync(articleId, entity, request.UpdatedByUserId, cancellationToken);
            var dto = await _knowledgeService.GetArticleAsync(updated.KnowledgeArticleId, cancellationToken);
            return Ok(_mapper.Map<KnowledgeArticleDetailDto>(dto));
        }
        catch (InvalidOperationException ex)
        {
            if (ex.Message.Contains("bulunamadı", StringComparison.OrdinalIgnoreCase))
            {
                return NotFound();
            }
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Unable to update article", detail: ex.Message);
        }
    }

    [HttpPost("{articleId:long}/submit")]
    [ProducesResponseType(typeof(KnowledgeArticleDetailDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SubmitForReview(long articleId, [FromBody] KnowledgeArticleApprovalRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        try
        {
            var article = await _knowledgeService.SubmitForReviewAsync(articleId, request.UserId, request.Notes, cancellationToken);
            var dto = await _knowledgeService.GetArticleAsync(article.KnowledgeArticleId, cancellationToken);
            return Ok(_mapper.Map<KnowledgeArticleDetailDto>(dto));
        }
        catch (InvalidOperationException ex)
        {
            if (ex.Message.Contains("bulunamadı", StringComparison.OrdinalIgnoreCase))
            {
                return NotFound();
            }
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Unable to submit article", detail: ex.Message);
        }
    }

    [HttpPost("{articleId:long}/publish")]
    [ProducesResponseType(typeof(KnowledgeArticleDetailDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> PublishArticle(long articleId, [FromBody] KnowledgeArticleApprovalRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        try
        {
            var article = await _knowledgeService.PublishArticleAsync(articleId, request.UserId, request.Notes, cancellationToken);
            var dto = await _knowledgeService.GetArticleAsync(article.KnowledgeArticleId, cancellationToken);
            return Ok(_mapper.Map<KnowledgeArticleDetailDto>(dto));
        }
        catch (InvalidOperationException ex)
        {
            if (ex.Message.Contains("bulunamadı", StringComparison.OrdinalIgnoreCase))
            {
                return NotFound();
            }
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Unable to publish article", detail: ex.Message);
        }
    }

    [HttpPost("{articleId:long}/reject")]
    [ProducesResponseType(typeof(KnowledgeArticleDetailDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> RejectArticle(long articleId, [FromBody] KnowledgeArticleApprovalRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        try
        {
            var article = await _knowledgeService.RejectArticleAsync(articleId, request.UserId, request.Notes, cancellationToken);
            var dto = await _knowledgeService.GetArticleAsync(article.KnowledgeArticleId, cancellationToken);
            return Ok(_mapper.Map<KnowledgeArticleDetailDto>(dto));
        }
        catch (InvalidOperationException ex)
        {
            if (ex.Message.Contains("bulunamadı", StringComparison.OrdinalIgnoreCase))
            {
                return NotFound();
            }
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Unable to reject article", detail: ex.Message);
        }
    }

    [HttpGet("{articleId:long}/audit")]
    [ProducesResponseType(typeof(IEnumerable<KnowledgeArticleAuditDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAudit(long articleId, CancellationToken cancellationToken)
    {
        var audit = await _knowledgeService.GetAuditAsync(articleId, cancellationToken);
        return Ok(_mapper.Map<IEnumerable<KnowledgeArticleAuditDto>>(audit));
    }

    [HttpPost("{articleId:long}/feedback")]
    [ProducesResponseType(typeof(ArticleFeedbackDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> AddFeedback(long articleId, [FromBody] AddArticleFeedbackRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var feedback = _mapper.Map<ArticleFeedback>(request);
        var created = await _knowledgeService.AddFeedbackAsync(articleId, feedback, cancellationToken);
        return CreatedAtAction(nameof(GetArticle), new { articleId }, _mapper.Map<ArticleFeedbackDto>(created));
    }
}

