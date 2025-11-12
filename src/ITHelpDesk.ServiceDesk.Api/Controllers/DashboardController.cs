using System;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using ITHelpDesk.ServiceDesk.Api.Dtos;
using ITHelpDesk.ServiceDesk.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.ServiceDesk.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly IReportingService _reportingService;
    private readonly IMapper _mapper;

    public DashboardController(IReportingService reportingService, IMapper mapper)
    {
        _reportingService = reportingService;
        _mapper = mapper;
    }

    [HttpGet]
    [ProducesResponseType(typeof(DashboardSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDashboard([FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, [FromQuery] int agentLookbackMinutes = 60, CancellationToken cancellationToken = default)
    {
        var ticketOverviewTask = _reportingService.GetTicketOverviewAsync(fromUtc, toUtc, cancellationToken);
        var agentHealthTask = _reportingService.GetAgentHealthAsync(agentLookbackMinutes <= 0 ? 60 : agentLookbackMinutes, cancellationToken);

        await Task.WhenAll(ticketOverviewTask, agentHealthTask);

        var dto = new DashboardSummaryDto
        {
            TicketOverview = _mapper.Map<DashboardOverviewDto>(ticketOverviewTask.Result),
            AgentHealth = _mapper.Map<AgentHealthSummaryDto>(agentHealthTask.Result)
        };

        return Ok(dto);
    }
}

