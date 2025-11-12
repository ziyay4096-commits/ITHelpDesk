using AutoMapper;
using ITHelpDesk.ServiceDesk.Api.Dtos;
using ITHelpDesk.ServiceDesk.Core.Entities;
using ITHelpDesk.ServiceDesk.Core.Models;

namespace ITHelpDesk.ServiceDesk.Api.Mappings;

public class AgentCommandMappingProfile : Profile
{
    public AgentCommandMappingProfile()
    {
        CreateMap<CreateAgentCommandRequest, AgentCommand>();
        CreateMap<AgentCommand, AgentCommandDto>();
        CreateMap<AgentCommandSummaryModel, AgentCommandSummaryDto>();
    }
}

