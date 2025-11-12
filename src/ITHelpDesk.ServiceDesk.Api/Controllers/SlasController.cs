using AutoMapper;
using ITHelpDesk.ServiceDesk.Api.Dtos;
using ITHelpDesk.ServiceDesk.Core.Entities;
using ITHelpDesk.ServiceDesk.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.ServiceDesk.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SlasController : ControllerBase
{
    private readonly ISlaService _slaService;
    private readonly IMapper _mapper;

    public SlasController(ISlaService slaService, IMapper mapper)
    {
        _slaService = slaService;
        _mapper = mapper;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<SlaDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSlas(CancellationToken cancellationToken)
    {
        var slas = await _slaService.GetSlasAsync(cancellationToken);
        return Ok(_mapper.Map<IEnumerable<SlaDto>>(slas));
    }

    [HttpGet("{slaId:int}")]
    [ProducesResponseType(typeof(SlaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSla(int slaId, CancellationToken cancellationToken)
    {
        var sla = await _slaService.GetSlaAsync(slaId, cancellationToken);
        if (sla is null)
        {
            return NotFound();
        }

        return Ok(_mapper.Map<SlaDto>(sla));
    }

    [HttpPost]
    [ProducesResponseType(typeof(SlaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateSla([FromBody] CreateSlaRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var entity = _mapper.Map<Sla>(request);
        var created = await _slaService.CreateSlaAsync(entity, cancellationToken);
        if (request.CreatedByUserId.HasValue)
        {
            await _slaService.SubmitForApprovalAsync(created.SlaId, request.CreatedByUserId.Value, "Created", cancellationToken);
            created = await _slaService.GetSlaAsync(created.SlaId, cancellationToken) ?? created;
        }

        var dto = _mapper.Map<SlaDto>(created);
        return CreatedAtAction(nameof(GetSla), new { slaId = dto.SlaId }, dto);
    }

    [HttpPut("{slaId:int}")]
    [ProducesResponseType(typeof(SlaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateSla(int slaId, [FromBody] UpdateSlaRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var entity = _mapper.Map<Sla>(request);
        try
        {
            var updated = await _slaService.UpdateSlaAsync(slaId, entity, request.UpdatedByUserId, cancellationToken);
            return Ok(_mapper.Map<SlaDto>(updated));
        }
        catch (InvalidOperationException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Unable to update SLA", detail: ex.Message);
        }
    }

    [HttpPost("{slaId:int}/submit")]
    [ProducesResponseType(typeof(SlaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SubmitForApproval(int slaId, [FromBody] SlaApprovalActionRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        try
        {
            var sla = await _slaService.SubmitForApprovalAsync(slaId, request.UserId, request.Notes, cancellationToken);
            return Ok(_mapper.Map<SlaDto>(sla));
        }
        catch (InvalidOperationException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Unable to submit SLA", detail: ex.Message);
        }
    }

    [HttpPost("{slaId:int}/approve")]
    [ProducesResponseType(typeof(SlaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ApproveSla(int slaId, [FromBody] SlaApprovalActionRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        try
        {
            var sla = await _slaService.ApproveSlaAsync(slaId, request.UserId, request.Notes, cancellationToken);
            return Ok(_mapper.Map<SlaDto>(sla));
        }
        catch (InvalidOperationException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Unable to approve SLA", detail: ex.Message);
        }
    }

    [HttpPost("{slaId:int}/reject")]
    [ProducesResponseType(typeof(SlaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RejectSla(int slaId, [FromBody] SlaApprovalActionRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        try
        {
            var sla = await _slaService.RejectSlaAsync(slaId, request.UserId, request.Notes, cancellationToken);
            return Ok(_mapper.Map<SlaDto>(sla));
        }
        catch (InvalidOperationException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Unable to reject SLA", detail: ex.Message);
        }
    }

    [HttpGet("{slaId:int}/audit")]
    [ProducesResponseType(typeof(IEnumerable<SlaAuditDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSlaAudit(int slaId, CancellationToken cancellationToken)
    {
        var audit = await _slaService.GetSlaAuditAsync(slaId, cancellationToken);
        return Ok(_mapper.Map<IEnumerable<SlaAuditDto>>(audit));
    }

    [HttpGet("calendars")]
    [ProducesResponseType(typeof(IEnumerable<CalendarDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCalendars(CancellationToken cancellationToken)
    {
        var calendars = await _slaService.GetCalendarsAsync(cancellationToken);
        return Ok(_mapper.Map<IEnumerable<CalendarDto>>(calendars));
    }

    [HttpPost("calendars")]
    [ProducesResponseType(typeof(CalendarDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateCalendar([FromBody] CreateCalendarRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var calendar = _mapper.Map<Calendar>(request);
        var holidays = _mapper.Map<IEnumerable<Holiday>>(request.Holidays);
        var created = await _slaService.CreateCalendarAsync(calendar, holidays, cancellationToken);
        return CreatedAtAction(nameof(GetCalendars), null, _mapper.Map<CalendarDto>(created));
    }
}

