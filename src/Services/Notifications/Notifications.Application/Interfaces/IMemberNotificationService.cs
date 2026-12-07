using System.Threading;
using System.Threading.Tasks;
using GymPlatform.Contracts.Events;

namespace Notifications.Application.Interfaces;

public interface IMemberNotificationService
{
    Task NotifyOwnerOnMemberRegisteredAsync(
        MemberRegisteredV1 message,
        CancellationToken cancellationToken = default);

    Task NotifyMemberOnRegisteredAsync(
        MemberRegisteredV1 message,
        CancellationToken cancellationToken = default);

    Task NotifyMemberPaymentLinkCreatedAsync(
        PaymentLinkCreatedV1 message,
        CancellationToken cancellationToken = default);

    Task NotifyMemberPaymentCapturedAsync(
        PaymentCapturedV1 message,
        CancellationToken cancellationToken = default);
}
