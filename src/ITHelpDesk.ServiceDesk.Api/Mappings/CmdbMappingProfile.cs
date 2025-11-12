using AutoMapper;
using ITHelpDesk.ServiceDesk.Api.Dtos;
using ITHelpDesk.ServiceDesk.Core.Entities;

namespace ITHelpDesk.ServiceDesk.Api.Mappings;

public class CmdbMappingProfile : Profile
{
    public CmdbMappingProfile()
    {
        CreateMap<CreateConfigurationItemRequest, ConfigurationItem>();
        CreateMap<UpdateConfigurationItemRequest, ConfigurationItem>();

        CreateMap<ConfigurationItem, ConfigurationItemDto>();
        CreateMap<ConfigurationItem, ConfigurationItemDetailDto>()
            .ForMember(dest => dest.OwnerTeamName, opt => opt.MapFrom(src => src.OwnerTeam != null ? src.OwnerTeam.Name : null))
            .ForMember(dest => dest.Children, opt => opt.MapFrom(src => src.Children))
            .ForMember(dest => dest.LinkedTickets, opt => opt.MapFrom(src => src.TicketLinks));

        CreateMap<ConfigurationItem, ConfigurationItemChildDto>();
        CreateMap<TicketConfigurationItem, TicketLinkDto>()
            .ForMember(dest => dest.TicketNumber, opt => opt.MapFrom(src => src.Ticket.TicketNumber))
            .ForMember(dest => dest.Title, opt => opt.MapFrom(src => src.Ticket.Title));
    }
}

