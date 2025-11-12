using System.Threading;
using System.Threading.Tasks;
using ITHelpDesk.ServiceDesk.Core.Models;

namespace ITHelpDesk.ServiceDesk.Core.Services;

public interface IAlertNotificationService
{
    Task NotifyAlertRaisedAsync(AlertNotificationModel model, CancellationToken cancellationToken = default);
    Task NotifyAlertResolvedAsync(AlertNotificationModel model, CancellationToken cancellationToken = default);
}


