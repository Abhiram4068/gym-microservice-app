using System.Threading;
using System.Threading.Tasks;

namespace Notifications.Application.Interfaces;

public interface ISmsSender
{
    Task SendSmsAsync(
        string toPhoneNumber,
        string message,
        CancellationToken cancellationToken = default);
}
