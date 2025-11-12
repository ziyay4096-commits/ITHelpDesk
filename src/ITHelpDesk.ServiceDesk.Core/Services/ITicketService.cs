using ITHelpDesk.ServiceDesk.Core.Entities;
using ITHelpDesk.ServiceDesk.Core.Models;

namespace ITHelpDesk.ServiceDesk.Core.Services;

public interface ITicketService
{
    Task<IReadOnlyList<Ticket>> GetTicketsAsync(TicketQuery query, CancellationToken cancellationToken = default);
    Task<Ticket?> GetTicketAsync(long ticketId, CancellationToken cancellationToken = default);
    Task<Ticket> CreateTicketAsync(Ticket ticket, int createdByUserId, CancellationToken cancellationToken = default);
    Task<Ticket> UpdateTicketAsync(long ticketId, TicketUpdateModel updateModel, int updatedByUserId, CancellationToken cancellationToken = default);
    Task<Ticket> TransitionTicketAsync(long ticketId, TicketTransitionModel transition, CancellationToken cancellationToken = default);
    Task AddWorklogAsync(long ticketId, Worklog worklog, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Worklog>> GetWorklogsAsync(long ticketId, CancellationToken cancellationToken = default);
}

