using System;
using AutoMapper;
using ITHelpDesk.ServiceDesk.Api.Dtos;
using ITHelpDesk.ServiceDesk.Core.Entities;
using ITHelpDesk.ServiceDesk.Core.Models;
using ITHelpDesk.ServiceDesk.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.ServiceDesk.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TicketsController : ControllerBase
{
    private readonly ITicketService _ticketService;
    private readonly IMapper _mapper;
    private readonly ILogger<TicketsController> _logger;

    public TicketsController(
        ITicketService ticketService,
        IMapper mapper,
        ILogger<TicketsController> logger)
    {
        _ticketService = ticketService;
        _mapper = mapper;
        _logger = logger;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<TicketSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTickets([FromQuery] string? status, [FromQuery] int? ownerTeamId,
        [FromQuery] int? assignedUserId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        [FromQuery] string? search = null, CancellationToken cancellationToken = default)
    {
        var query = new TicketQuery
        {
            Status = status,
            OwnerTeamId = ownerTeamId,
            AssignedUserId = assignedUserId,
            Page = page,
            PageSize = pageSize,
            Search = search
        };

        var tickets = await _ticketService.GetTicketsAsync(query, cancellationToken);
        var result = _mapper.Map<IEnumerable<TicketSummaryDto>>(tickets);
        return Ok(result);
    }

    [HttpGet("{ticketId:long}")]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTicket(long ticketId, CancellationToken cancellationToken = default)
    {
        var ticket = await _ticketService.GetTicketAsync(ticketId, cancellationToken);
        if (ticket is null)
        {
            return NotFound();
        }

        var dto = _mapper.Map<TicketDetailDto>(ticket);
        return Ok(dto);
    }

    [HttpPost]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateTicket([FromBody] CreateTicketRequest request, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var ticket = _mapper.Map<Ticket>(request);
        try
        {
            var createdBy = request.CreatedByUserId ?? request.RequesterId;
            ticket = await _ticketService.CreateTicketAsync(ticket, createdBy, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ticket oluşturulurken hata oluştu.");
            return Problem(title: "Ticket oluşturulamadı", detail: ex.Message);
        }

        var dto = _mapper.Map<TicketDetailDto>(ticket);
        return CreatedAtAction(nameof(GetTicket), new { ticketId = ticket.TicketId }, dto);
    }

    [HttpPut("{ticketId:long}")]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateTicket(long ticketId, [FromBody] UpdateTicketRequest request, CancellationToken cancellationToken = default)
    {
        var updateModel = _mapper.Map<TicketUpdateModel>(request);

        try
        {
            var updated = await _ticketService.UpdateTicketAsync(ticketId, updateModel, request.UpdatedByUserId, cancellationToken);
            var dto = _mapper.Map<TicketDetailDto>(updated);
            return Ok(dto);
        }
        catch (InvalidOperationException)
        {
            return NotFound();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ticket güncellenirken hata oluştu.");
            return Problem(title: "Ticket güncellenemedi", detail: ex.Message);
        }
    }

    [HttpPost("{ticketId:long}/transition")]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> TransitionTicket(long ticketId, [FromBody] TicketTransitionRequest request, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var transitionModel = _mapper.Map<TicketTransitionModel>(request);

        try
        {
            var updated = await _ticketService.TransitionTicketAsync(ticketId, transitionModel, cancellationToken);
            var dto = _mapper.Map<TicketDetailDto>(updated);
            return Ok(dto);
        }
        catch (InvalidOperationException ex)
        {
            if (ex.Message.Contains("bulunamadı", StringComparison.OrdinalIgnoreCase))
            {
                return NotFound();
            }

            return Problem(title: "Ticket durumu güncellenemedi", detail: ex.Message);
        }
    }

    [HttpPost("{ticketId:long}/worklogs")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddWorklog(long ticketId, [FromBody] AddWorklogRequest request, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var worklog = _mapper.Map<Worklog>(request);
        worklog.UserId = request.UserId;
        worklog.WorkDateUtc = request.WorkDateUtc ?? DateTime.UtcNow;

        try
        {
            await _ticketService.AddWorklogAsync(ticketId, worklog, cancellationToken);
            return NoContent();
        }
        catch (InvalidOperationException)
        {
            return NotFound();
        }
    }

    [HttpGet("{ticketId:long}/worklogs")]
    [ProducesResponseType(typeof(IEnumerable<WorklogDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetWorklogs(long ticketId, CancellationToken cancellationToken = default)
    {
        var worklogs = await _ticketService.GetWorklogsAsync(ticketId, cancellationToken);
        var dto = _mapper.Map<IEnumerable<WorklogDto>>(worklogs);
        return Ok(dto);
    }
}

