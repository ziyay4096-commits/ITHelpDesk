using AutoMapper;
using ITHelpDesk.ServiceDesk.Api.Dtos;
using ITHelpDesk.ServiceDesk.Core.Entities;
using ITHelpDesk.ServiceDesk.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace ITHelpDesk.ServiceDesk.Api.Controllers;

[ApiController]
[Route("api/configuration-items")]
public class ConfigurationItemsController : ControllerBase
{
    private readonly ICmdbService _cmdbService;
    private readonly IMapper _mapper;

    public ConfigurationItemsController(ICmdbService cmdbService, IMapper mapper)
    {
        _cmdbService = cmdbService;
        _mapper = mapper;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<ConfigurationItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetConfigurationItems([FromQuery] string? type, CancellationToken cancellationToken)
    {
        var items = await _cmdbService.GetConfigurationItemsAsync(type, cancellationToken);
        return Ok(_mapper.Map<IEnumerable<ConfigurationItemDto>>(items));
    }

    [HttpGet("{configurationItemId:long}")]
    [ProducesResponseType(typeof(ConfigurationItemDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetConfigurationItem(long configurationItemId, CancellationToken cancellationToken)
    {
        var item = await _cmdbService.GetConfigurationItemAsync(configurationItemId, cancellationToken);
        if (item is null)
        {
            return NotFound();
        }

        return Ok(_mapper.Map<ConfigurationItemDetailDto>(item));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ConfigurationItemDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateConfigurationItem([FromBody] CreateConfigurationItemRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var entity = _mapper.Map<ConfigurationItem>(request);
        var created = await _cmdbService.CreateConfigurationItemAsync(entity, cancellationToken);
        return CreatedAtAction(nameof(GetConfigurationItem), new { configurationItemId = created.ConfigurationItemId }, _mapper.Map<ConfigurationItemDto>(created));
    }

    [HttpPut("{configurationItemId:long}")]
    [ProducesResponseType(typeof(ConfigurationItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateConfigurationItem(long configurationItemId, [FromBody] UpdateConfigurationItemRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var entity = _mapper.Map<ConfigurationItem>(request);
        try
        {
            var updated = await _cmdbService.UpdateConfigurationItemAsync(configurationItemId, entity, cancellationToken);
            return Ok(_mapper.Map<ConfigurationItemDto>(updated));
        }
        catch (InvalidOperationException)
        {
            return NotFound();
        }
    }

    [HttpPost("{configurationItemId:long}/link-ticket")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> LinkTicket(long configurationItemId, [FromBody] LinkTicketRequest request, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        await _cmdbService.LinkTicketAsync(request.TicketId, configurationItemId, request.RelationshipType, request.LinkedByUserId, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{configurationItemId:long}/link-ticket/{ticketId:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UnlinkTicket(long configurationItemId, long ticketId, CancellationToken cancellationToken)
    {
        await _cmdbService.UnlinkTicketAsync(ticketId, configurationItemId, cancellationToken);
        return NoContent();
    }
}

