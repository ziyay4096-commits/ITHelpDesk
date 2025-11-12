using AutoMapper;
using ITHelpDesk.ServiceDesk.Api.Dtos;
using ITHelpDesk.ServiceDesk.Core.Models;

namespace ITHelpDesk.ServiceDesk.Api.Mappings;

public class DashboardMappingProfile : Profile
{
    public DashboardMappingProfile()
    {
        CreateMap<DashboardOverviewModel, DashboardOverviewDto>();
        CreateMap<AgentHealthReportModel, AgentHealthSummaryDto>();
    }
}

