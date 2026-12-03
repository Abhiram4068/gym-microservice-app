using System.Linq;
using System.Threading.Tasks;
using GymPlatform.Contracts.Events;
using MassTransit;
using Members.Application.Interfaces.Repositories;
using Members.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Members.Infrastructure.Messaging.Consumers;

/// <summary>
/// Synchronizes MembershipPlan projections from Billing into Members' local PlanSummaries table.
/// </summary>
public sealed class MembershipPlanSyncedConsumer : IConsumer<MembershipPlanSyncedV1>
{
    private readonly IPlanSummaryRepository _planSummaryRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<MembershipPlanSyncedConsumer> _logger;

    public MembershipPlanSyncedConsumer(
        IPlanSummaryRepository planSummaryRepository,
        IUnitOfWork unitOfWork,
        ILogger<MembershipPlanSyncedConsumer> logger)
    {
        _planSummaryRepository = planSummaryRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<MembershipPlanSyncedV1> context)
    {
        var message = context.Message;

        await _planSummaryRepository.UpsertAsync(
            new PlanSummary
            {
                PlanId = message.PlanId,
                GymId = message.GymId,
                Name = message.Name,
                Description = message.Description,
                Perks = message.Perks?.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p.Trim()).ToList() ?? new(),
                DurationValue = message.DurationValue,
                DurationUnit = message.DurationUnit,
                Price = message.Price,
                IsActive = message.IsActive,
                IsDeleted = message.IsDeleted,
                SyncedAtUtc = message.OccurredAtUtc
            },
            context.CancellationToken);

        await _unitOfWork.SaveChangesAsync(context.CancellationToken);

        _logger.LogInformation(
            "Synced PlanSummary {PlanId} ({PlanName}, Active={IsActive}, Deleted={IsDeleted}) for Gym {GymId} (EventId: {EventId}).",
            message.PlanId, message.Name, message.IsActive, message.IsDeleted, message.GymId, message.EventId);
    }
}
