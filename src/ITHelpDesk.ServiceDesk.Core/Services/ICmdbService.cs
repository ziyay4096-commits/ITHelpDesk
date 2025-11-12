using ITHelpDesk.ServiceDesk.Core.Entities;

namespace ITHelpDesk.ServiceDesk.Core.Services;

public interface ICmdbService
{
    Task<IReadOnlyList<ConfigurationItem>> GetConfigurationItemsAsync(string? type = null, CancellationToken cancellationToken = default);
    Task<ConfigurationItem?> GetConfigurationItemAsync(long configurationItemId, CancellationToken cancellationToken = default);
    Task<ConfigurationItem> CreateConfigurationItemAsync(ConfigurationItem item, CancellationToken cancellationToken = default);
    Task<ConfigurationItem> UpdateConfigurationItemAsync(long configurationItemId, ConfigurationItem item, CancellationToken cancellationToken = default);
    Task LinkTicketAsync(long ticketId, long configurationItemId, string? relationshipType, int linkedByUserId, CancellationToken cancellationToken = default);
    Task UnlinkTicketAsync(long ticketId, long configurationItemId, CancellationToken cancellationToken = default);
}

