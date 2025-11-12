using ITHelpDesk.ServiceDesk.Core.Entities;
using ITHelpDesk.ServiceDesk.Core.Services;
using ITHelpDesk.ServiceDesk.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.ServiceDesk.Infrastructure.Services;

public class CmdbService : ICmdbService
{
    private readonly ServiceDeskDbContext _context;

    public CmdbService(ServiceDeskDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<ConfigurationItem>> GetConfigurationItemsAsync(string? type = null, CancellationToken cancellationToken = default)
    {
        var query = _context.ConfigurationItems
            .AsNoTracking()
            .Include(ci => ci.OwnerTeam)
            .Include(ci => ci.Children)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(type))
        {
            query = query.Where(ci => ci.CiType == type);
        }

        return await query.OrderBy(ci => ci.Name).ToListAsync(cancellationToken);
    }

    public async Task<ConfigurationItem?> GetConfigurationItemAsync(long configurationItemId, CancellationToken cancellationToken = default)
    {
        return await _context.ConfigurationItems
            .AsNoTracking()
            .Include(ci => ci.OwnerTeam)
            .Include(ci => ci.Children)
            .Include(ci => ci.TicketLinks)
                .ThenInclude(tci => tci.Ticket)
            .FirstOrDefaultAsync(ci => ci.ConfigurationItemId == configurationItemId, cancellationToken);
    }

    public async Task<ConfigurationItem> CreateConfigurationItemAsync(ConfigurationItem item, CancellationToken cancellationToken = default)
    {
        if (item is null)
        {
            throw new ArgumentNullException(nameof(item));
        }

        await ValidateConfigurationItemAsync(item, null, cancellationToken);

        item.CreatedUtc = DateTime.UtcNow;
        item.UpdatedUtc = item.CreatedUtc;

        await _context.ConfigurationItems.AddAsync(item, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return item;
    }

    public async Task<ConfigurationItem> UpdateConfigurationItemAsync(long configurationItemId, ConfigurationItem item, CancellationToken cancellationToken = default)
    {
        var existing = await _context.ConfigurationItems.FirstOrDefaultAsync(ci => ci.ConfigurationItemId == configurationItemId, cancellationToken);
        if (existing is null)
        {
            throw new InvalidOperationException($"Configuration item {configurationItemId} bulunamadı.");
        }

        await ValidateConfigurationItemAsync(item, existing, cancellationToken);

        existing.Name = item.Name;
        existing.CiType = item.CiType;
        existing.Status = item.Status;
        existing.Environment = item.Environment;
        existing.OwnerTeamId = item.OwnerTeamId;
        existing.ParentCiId = item.ParentCiId;
        existing.Description = item.Description;
        existing.CoreKartId = item.CoreKartId;
        existing.UpdatedUtc = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);
        return existing;
    }

    public async Task LinkTicketAsync(long ticketId, long configurationItemId, string? relationshipType, int linkedByUserId, CancellationToken cancellationToken = default)
    {
        var exists = await _context.TicketConfigurationItems.AnyAsync(tci =>
            tci.TicketId == ticketId && tci.ConfigurationItemId == configurationItemId, cancellationToken);

        if (exists)
        {
            return;
        }

        var link = new TicketConfigurationItem
        {
            TicketId = ticketId,
            ConfigurationItemId = configurationItemId,
            RelationshipType = relationshipType,
            LinkedUtc = DateTime.UtcNow,
            LinkedByUserId = linkedByUserId
        };

        await _context.TicketConfigurationItems.AddAsync(link, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UnlinkTicketAsync(long ticketId, long configurationItemId, CancellationToken cancellationToken = default)
    {
        var link = await _context.TicketConfigurationItems
            .FirstOrDefaultAsync(tci => tci.TicketId == ticketId && tci.ConfigurationItemId == configurationItemId, cancellationToken);

        if (link is null)
        {
            return;
        }

        _context.TicketConfigurationItems.Remove(link);
        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task ValidateConfigurationItemAsync(ConfigurationItem candidate, ConfigurationItem? existing, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(candidate.CiKey))
        {
            throw new ArgumentException("CI key is required", nameof(candidate.CiKey));
        }

        var ciKeyQuery = _context.ConfigurationItems.AsNoTracking()
            .Where(ci => ci.CiKey == candidate.CiKey);
        if (existing != null)
        {
            ciKeyQuery = ciKeyQuery.Where(ci => ci.ConfigurationItemId != existing.ConfigurationItemId);
        }

        if (await ciKeyQuery.AnyAsync(cancellationToken))
        {
            throw new InvalidOperationException($"CI key '{candidate.CiKey}' is already in use.");
        }

        if (candidate.OwnerTeamId.HasValue)
        {
            var teamExists = await _context.Teams.AsNoTracking().AnyAsync(t => t.TeamId == candidate.OwnerTeamId.Value, cancellationToken);
            if (!teamExists)
            {
                throw new InvalidOperationException($"Owner team {candidate.OwnerTeamId} bulunamadı.");
            }
        }

        if (candidate.ParentCiId.HasValue)
        {
            if (existing != null && candidate.ParentCiId.Value == existing.ConfigurationItemId)
            {
                throw new InvalidOperationException("CI cannot be its own parent.");
            }

            var parent = await _context.ConfigurationItems.AsNoTracking().FirstOrDefaultAsync(ci => ci.ConfigurationItemId == candidate.ParentCiId.Value, cancellationToken);
            if (parent is null)
            {
                throw new InvalidOperationException($"Parent CI {candidate.ParentCiId} bulunamadı.");
            }

            if (existing != null)
            {
                var isCycle = await IsDescendantAsync(candidate.ParentCiId.Value, existing.ConfigurationItemId, cancellationToken);
                if (isCycle)
                {
                    throw new InvalidOperationException("Parent assignment would create a circular dependency.");
                }
            }
        }
    }

    private async Task<bool> IsDescendantAsync(long rootId, long searchId, CancellationToken cancellationToken)
    {
        var currentId = rootId;
        while (true)
        {
            if (currentId == searchId)
            {
                return true;
            }

            var parentId = await _context.ConfigurationItems
                .AsNoTracking()
                .Where(ci => ci.ConfigurationItemId == currentId)
                .Select(ci => ci.ParentCiId)
                .FirstOrDefaultAsync(cancellationToken);

            if (!parentId.HasValue)
            {
                return false;
            }

            currentId = parentId.Value;
        }
    }
}

