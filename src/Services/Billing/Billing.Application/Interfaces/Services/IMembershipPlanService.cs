using System;
using System.Threading;
using System.Threading.Tasks;
using Billing.Application.DTOs.Plans;
using GymPlatform.Common.Responses;

namespace Billing.Application.Interfaces.Services;

public interface IMembershipPlanService
{
    Task<ApiResponse<MembershipPlanDto>> CreatePlanAsync(
        Guid gymId,
        Guid userId,
        CreateMembershipPlanRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<PagedResult<MembershipPlanDto>>> GetPlansByGymIdAsync(
        Guid gymId,
        GetMembershipPlansRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<MembershipPlanDto>> GetPlanByIdAsync(
        Guid gymId,
        Guid planId,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<MembershipPlanDto>> UpdatePlanAsync(
        Guid gymId,
        Guid userId,
        Guid planId,
        UpdateMembershipPlanRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<MembershipPlanDto>> TogglePlanStatusAsync(
        Guid gymId,
        Guid userId,
        Guid planId,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<bool>> DeletePlanAsync(
        Guid gymId,
        Guid userId,
        Guid planId,
        CancellationToken cancellationToken = default);
}
