using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Billing.Application.DTOs.Plans;
using Billing.Application.Interfaces.Repositories;
using Billing.Application.Interfaces.Services;
using Billing.Domain.Entities;
using FluentValidation;
using GymPlatform.Common.Messaging;
using GymPlatform.Common.Pagination;
using GymPlatform.Common.Responses;
using GymPlatform.Contracts.Events;
using Microsoft.Extensions.Logging;

namespace Billing.Application.Services;

public class MembershipPlanService : IMembershipPlanService
{
    private readonly IMembershipPlanRepository _planRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreateMembershipPlanRequestDto> _createValidator;
    private readonly IValidator<UpdateMembershipPlanRequestDto> _updateValidator;
    private readonly IEventBus _eventBus;
    private readonly ILogger<MembershipPlanService> _logger;

    public MembershipPlanService(
        IMembershipPlanRepository planRepository,
        IUnitOfWork unitOfWork,
        IValidator<CreateMembershipPlanRequestDto> createValidator,
        IValidator<UpdateMembershipPlanRequestDto> updateValidator,
        IEventBus eventBus,
        ILogger<MembershipPlanService> logger)
    {
        _planRepository = planRepository;
        _unitOfWork = unitOfWork;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _eventBus = eventBus;
        _logger = logger;
    }

    public async Task<ApiResponse<MembershipPlanDto>> CreatePlanAsync(
        Guid gymId,
        Guid userId,
        CreateMembershipPlanRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var validation = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return ApiResponse<MembershipPlanDto>.ValidationFail(
                "Validation failed.",
                validation.Errors.ConvertAll(e => e.ErrorMessage));
        }

        var trimmedName = request.Name.Trim();
        if (await _planRepository.ExistsByNameAsync(gymId, trimmedName, null, cancellationToken))
        {
            return ApiResponse<MembershipPlanDto>.Conflict(
                $"A membership plan named '{trimmedName}' already exists in this gym.");
        }

        var plan = MembershipPlan.Create(
            gymId,
            trimmedName,
            request.Description,
            request.Perks,
            request.DurationValue,
            request.DurationUnit,
            request.Price,
            userId,
            request.IsActive);

        await _planRepository.AddAsync(plan, cancellationToken);
        await PublishPlanSyncedAsync(plan, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Created MembershipPlan {PlanId} ({PlanName}) for Gym {GymId} by User {UserId}.",
            plan.Id, plan.Name, gymId, userId);

        return ApiResponse<MembershipPlanDto>.Ok(MapToDto(plan), "Membership plan created successfully.");
    }

    public async Task<ApiResponse<PagedResult<MembershipPlanDto>>> GetPlansByGymIdAsync(
        Guid gymId,
        GetMembershipPlansRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var (pageNumber, pageSize) = PaginationHelper.Normalize(request.PageNumber, request.PageSize);

        var (plans, totalCount) = await _planRepository.GetPagedByGymIdAsync(
            gymId,
            request.Search,
            request.IsActive,
            request.SortBy,
            request.SortOrder,
            pageNumber,
            pageSize,
            cancellationToken);

        var items = plans.Select(MapToDto).ToList();
        return ApiResponse<PagedResult<MembershipPlanDto>>.Ok(
            PagedResult<MembershipPlanDto>.Create(items, totalCount, pageNumber, pageSize),
            "Membership plans retrieved successfully.");
    }

    public async Task<ApiResponse<MembershipPlanDto>> GetPlanByIdAsync(
        Guid gymId,
        Guid planId,
        CancellationToken cancellationToken = default)
    {
        if (planId == Guid.Empty)
        {
            return ApiResponse<MembershipPlanDto>.ValidationFail("A valid Plan ID must be provided.");
        }

        var plan = await _planRepository.GetByIdAndGymIdAsync(planId, gymId, cancellationToken);
        if (plan == null)
        {
            return ApiResponse<MembershipPlanDto>.NotFound("Membership plan not found.");
        }

        return ApiResponse<MembershipPlanDto>.Ok(MapToDto(plan), "Membership plan retrieved successfully.");
    }

    public async Task<ApiResponse<MembershipPlanDto>> UpdatePlanAsync(
        Guid gymId,
        Guid userId,
        Guid planId,
        UpdateMembershipPlanRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (planId == Guid.Empty)
        {
            return ApiResponse<MembershipPlanDto>.ValidationFail("A valid Plan ID must be provided.");
        }

        var validation = await _updateValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            return ApiResponse<MembershipPlanDto>.ValidationFail(
                "Validation failed.",
                validation.Errors.ConvertAll(e => e.ErrorMessage));
        }

        var plan = await _planRepository.GetByIdAndGymIdForUpdateAsync(planId, gymId, cancellationToken);
        if (plan == null)
        {
            return ApiResponse<MembershipPlanDto>.NotFound("Membership plan not found.");
        }

        var trimmedName = request.Name.Trim();
        if (await _planRepository.ExistsByNameAsync(gymId, trimmedName, planId, cancellationToken))
        {
            return ApiResponse<MembershipPlanDto>.Conflict(
                $"A membership plan named '{trimmedName}' already exists in this gym.");
        }

        plan.Update(trimmedName, request.Description, request.Perks, request.DurationValue, request.DurationUnit, request.Price, userId);

        await PublishPlanSyncedAsync(plan, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Updated MembershipPlan {PlanId} ({PlanName}) for Gym {GymId} by User {UserId}.",
            plan.Id, plan.Name, gymId, userId);

        return ApiResponse<MembershipPlanDto>.Ok(MapToDto(plan), "Membership plan updated successfully.");
    }

    public async Task<ApiResponse<MembershipPlanDto>> TogglePlanStatusAsync(
        Guid gymId,
        Guid userId,
        Guid planId,
        CancellationToken cancellationToken = default)
    {
        if (planId == Guid.Empty)
        {
            return ApiResponse<MembershipPlanDto>.ValidationFail("A valid Plan ID must be provided.");
        }

        var plan = await _planRepository.GetByIdAndGymIdForUpdateAsync(planId, gymId, cancellationToken);
        if (plan == null)
        {
            return ApiResponse<MembershipPlanDto>.NotFound("Membership plan not found.");
        }

        plan.SetActive(!plan.IsActive, userId);

        await PublishPlanSyncedAsync(plan, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Toggled MembershipPlan {PlanId} active={IsActive} for Gym {GymId} by User {UserId}.",
            plan.Id, plan.IsActive, gymId, userId);

        return ApiResponse<MembershipPlanDto>.Ok(
            MapToDto(plan),
            plan.IsActive ? "Membership plan activated." : "Membership plan deactivated.");
    }

    public async Task<ApiResponse<bool>> DeletePlanAsync(
        Guid gymId,
        Guid userId,
        Guid planId,
        CancellationToken cancellationToken = default)
    {
        if (planId == Guid.Empty)
        {
            return ApiResponse<bool>.ValidationFail("A valid Plan ID must be provided.");
        }

        var plan = await _planRepository.GetByIdAndGymIdForUpdateAsync(planId, gymId, cancellationToken);
        if (plan == null)
        {
            return ApiResponse<bool>.NotFound("Membership plan not found.");
        }

        plan.SoftDelete(userId);

        await PublishPlanSyncedAsync(plan, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Soft-deleted MembershipPlan {PlanId} for Gym {GymId} by User {UserId}.",
            plan.Id, gymId, userId);

        return ApiResponse<bool>.Ok(true, "Membership plan deleted successfully.");
    }

    private Task PublishPlanSyncedAsync(MembershipPlan plan, CancellationToken cancellationToken)
    {
        return _eventBus.PublishAsync(
            new MembershipPlanSyncedV1(
                EventId: Guid.NewGuid(),
                OccurredAtUtc: DateTimeOffset.UtcNow,
                GymId: plan.GymId,
                PlanId: plan.Id,
                Name: plan.Name,
                Description: plan.Description,
                DurationValue: plan.DurationValue,
                DurationUnit: (int)plan.DurationUnit,
                Price: plan.Price,
                IsActive: plan.IsActive,
                IsDeleted: plan.DeletedAt.HasValue,
                Perks: plan.Perks),
            cancellationToken);
    }

    private static MembershipPlanDto MapToDto(MembershipPlan plan) => new()
    {
        Id = plan.Id,
        GymId = plan.GymId,
        Name = plan.Name,
        Description = plan.Description,
        Perks = plan.Perks,
        DurationValue = plan.DurationValue,
        DurationUnit = plan.DurationUnit,
        DurationUnitName = plan.DurationUnit.ToString(),
        Price = plan.Price,
        IsActive = plan.IsActive,
        CreatedBy = plan.CreatedBy,
        CreatedAt = plan.CreatedAt,
        UpdatedBy = plan.UpdatedBy,
        UpdatedAt = plan.UpdatedAt
    };
}
