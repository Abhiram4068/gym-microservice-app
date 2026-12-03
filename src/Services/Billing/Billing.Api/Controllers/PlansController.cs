using System;
using System.Threading;
using System.Threading.Tasks;
using Billing.Application.DTOs.Plans;
using Billing.Application.Interfaces.Services;
using GymPlatform.Common.Responses;
using GymPlatform.Common.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Billing.Api.Controllers;

[ApiController]
[Route("api/billing/plans")]
public class PlansController : ApiControllerBase
{
    private readonly IMembershipPlanService _planService;

    public PlansController(IMembershipPlanService planService)
    {
        _planService = planService;
    }

    [HttpGet]
    [Authorize(Roles = "2,3")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<MembershipPlanDto>>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetPlans(
        [FromQuery] GetMembershipPlansRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetGymId(out var gymId))
        {
            return Unauthorized(ApiResponse<PagedResult<MembershipPlanDto>>.Unauthorized("Missing or invalid gym identity claim."));
        }

        var result = await _planService.GetPlansByGymIdAsync(gymId, request, cancellationToken);
        return FromResult(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = "2,3")]
    [ProducesResponseType(typeof(ApiResponse<MembershipPlanDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<MembershipPlanDto>), 404)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetPlanById(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetGymId(out var gymId))
        {
            return Unauthorized(ApiResponse<MembershipPlanDto>.Unauthorized("Missing or invalid gym identity claim."));
        }

        var result = await _planService.GetPlanByIdAsync(gymId, id, cancellationToken);
        return FromResult(result);
    }

    [HttpPost]
    [Authorize(Roles = "2")]
    [ProducesResponseType(typeof(ApiResponse<MembershipPlanDto>), 201)]
    [ProducesResponseType(typeof(ApiResponse<MembershipPlanDto>), 400)]
    [ProducesResponseType(typeof(ApiResponse<MembershipPlanDto>), 409)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> CreatePlan(
        [FromBody] CreateMembershipPlanRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetGymId(out var gymId))
        {
            return Unauthorized(ApiResponse<MembershipPlanDto>.Unauthorized("Missing or invalid gym identity claim."));
        }

        var result = await _planService.CreatePlanAsync(gymId, User.GetUserId(), request, cancellationToken);
        if (!result.Success)
        {
            return FromResult(result);
        }

        return CreatedAtAction(nameof(GetPlanById), new { id = result.Data!.Id }, result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "2")]
    [ProducesResponseType(typeof(ApiResponse<MembershipPlanDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<MembershipPlanDto>), 400)]
    [ProducesResponseType(typeof(ApiResponse<MembershipPlanDto>), 404)]
    [ProducesResponseType(typeof(ApiResponse<MembershipPlanDto>), 409)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> UpdatePlan(
        [FromRoute] Guid id,
        [FromBody] UpdateMembershipPlanRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetGymId(out var gymId))
        {
            return Unauthorized(ApiResponse<MembershipPlanDto>.Unauthorized("Missing or invalid gym identity claim."));
        }

        var result = await _planService.UpdatePlanAsync(gymId, User.GetUserId(), id, request, cancellationToken);
        return FromResult(result);
    }

    [HttpPatch("{id:guid}/toggle-status")]
    [Authorize(Roles = "2")]
    [ProducesResponseType(typeof(ApiResponse<MembershipPlanDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<MembershipPlanDto>), 404)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> TogglePlanStatus(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetGymId(out var gymId))
        {
            return Unauthorized(ApiResponse<MembershipPlanDto>.Unauthorized("Missing or invalid gym identity claim."));
        }

        var result = await _planService.TogglePlanStatusAsync(gymId, User.GetUserId(), id, cancellationToken);
        return FromResult(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "2")]
    [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
    [ProducesResponseType(typeof(ApiResponse<bool>), 404)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> DeletePlan(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetGymId(out var gymId))
        {
            return Unauthorized(ApiResponse<bool>.Unauthorized("Missing or invalid gym identity claim."));
        }

        var result = await _planService.DeletePlanAsync(gymId, User.GetUserId(), id, cancellationToken);
        return FromResult(result);
    }
}
