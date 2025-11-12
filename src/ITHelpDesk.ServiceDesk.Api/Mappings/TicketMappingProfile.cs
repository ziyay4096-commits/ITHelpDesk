using System;
using System.Linq;
using AutoMapper;
using ITHelpDesk.ServiceDesk.Api.Dtos;
using ITHelpDesk.ServiceDesk.Core.Entities;
using ITHelpDesk.ServiceDesk.Core.Models;

namespace ITHelpDesk.ServiceDesk.Api.Mappings;

public class TicketMappingProfile : Profile
{
    public TicketMappingProfile()
    {
        CreateMap<CreateTicketRequest, Ticket>();
        CreateMap<UpdateTicketRequest, TicketUpdateModel>();
        CreateMap<AddWorklogRequest, Worklog>();
        CreateMap<TicketTransitionRequest, TicketTransitionModel>();

        CreateMap<Ticket, TicketSummaryDto>()
            .ForMember(dest => dest.OwnerTeam, opt => opt.MapFrom(src => src.OwnerTeam != null ? src.OwnerTeam.Name : null))
            .ForMember(dest => dest.Requester, opt => opt.MapFrom(src => $"{src.Requester.FirstName} {src.Requester.LastName}".Trim()))
            .ForMember(dest => dest.DueUtc, opt => opt.MapFrom(src => src.DueUtc));

        CreateMap<Worklog, WorklogDto>()
            .ForMember(dest => dest.User, opt => opt.MapFrom(src => src.User != null ? $"{src.User.FirstName} {src.User.LastName}".Trim() : null));

        CreateMap<TicketHistory, TicketHistoryDto>()
            .ForMember(dest => dest.ChangedBy, opt => opt.MapFrom(src => src.ChangedBy != null ? $"{src.ChangedBy.FirstName} {src.ChangedBy.LastName}".Trim() : null));

        CreateMap<Ticket, TicketDetailDto>()
            .IncludeBase<Ticket, TicketSummaryDto>()
            .ForMember(dest => dest.AssignedUser, opt => opt.MapFrom(src => src.AssignedUser != null ? $"{src.AssignedUser.FirstName} {src.AssignedUser.LastName}".Trim() : null))
            .ForMember(dest => dest.FirstResponseUtc, opt => opt.MapFrom(src => src.FirstResponseUtc))
            .ForMember(dest => dest.ResolvedUtc, opt => opt.MapFrom(src => src.ResolvedUtc))
            .ForMember(dest => dest.ClosedUtc, opt => opt.MapFrom(src => src.ClosedUtc))
            .ForMember(dest => dest.PendingReason, opt => opt.MapFrom(src => src.PendingReason))
            .ForMember(dest => dest.ResolutionSummary, opt => opt.MapFrom(src => src.ResolutionSummary))
            .ForMember(dest => dest.Worklogs, opt => opt.MapFrom(src => src.Worklogs.OrderByDescending(w => w.WorkDateUtc)))
            .ForMember(dest => dest.History, opt => opt.MapFrom(src => src.History.OrderByDescending(h => h.CreatedUtc)));
    }
}