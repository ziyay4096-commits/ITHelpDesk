using System.Linq;
using AutoMapper;
using ITHelpDesk.ServiceDesk.Api.Dtos;
using ITHelpDesk.ServiceDesk.Core.Entities;

namespace ITHelpDesk.ServiceDesk.Api.Mappings;

public class KnowledgeMappingProfile : Profile
{
    public KnowledgeMappingProfile()
    {
        CreateMap<CreateKnowledgeArticleRequest, KnowledgeArticle>();
        CreateMap<UpdateKnowledgeArticleRequest, KnowledgeArticle>();
        CreateMap<AddArticleFeedbackRequest, ArticleFeedback>();

        CreateMap<KnowledgeArticle, KnowledgeArticleSummaryDto>();

        CreateMap<KnowledgeArticle, KnowledgeArticleDetailDto>()
            .ForMember(dest => dest.OwnerName, opt => opt.MapFrom(src => src.Owner != null ? $"{src.Owner.FirstName} {src.Owner.LastName}".Trim() : null))
            .ForMember(dest => dest.Feedback, opt => opt.MapFrom(src => src.Feedback))
            .ForMember(dest => dest.Audit, opt => opt.MapFrom(src => src.AuditLog.OrderByDescending(a => a.CreatedUtc)));

        CreateMap<ArticleFeedback, ArticleFeedbackDto>()
            .ForMember(dest => dest.SubmittedBy, opt => opt.MapFrom(src => src.SubmittedBy != null ? $"{src.SubmittedBy.FirstName} {src.SubmittedBy.LastName}".Trim() : null));
        CreateMap<KnowledgeArticleAudit, KnowledgeArticleAuditDto>();
    }
}

