using System;
using System.Threading;
using System.Threading.Tasks;
using GymPlatform.Common.Responses;
using Identity.Application.DTOs.Response;
using Identity.Application.Interfaces.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace Identity.Api.Controllers;

[ApiController]
[Route("api/internal/gyms")]
public class InternalGymsController : ControllerBase
{
    private readonly IUserRepository _userRepository;

    public InternalGymsController(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    /// <summary>
    /// Internal service-to-service endpoint to retrieve gym and owner contact details by GymId.
    /// </summary>
    [HttpGet("{gymId:guid}/contact")]
    [ProducesResponseType(typeof(ApiResponse<GymContactDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<GymContactDto>), 404)]
    public async Task<IActionResult> GetGymContact([FromRoute] Guid gymId, CancellationToken cancellationToken)
    {
        if (gymId == Guid.Empty)
        {
            return BadRequest(ApiResponse<GymContactDto>.ValidationFail("Valid GymId is required."));
        }

        var owner = await _userRepository.GetGymOwnerByGymIdAsync(gymId, cancellationToken);
        if (owner?.Gym == null)
        {
            return NotFound(ApiResponse<GymContactDto>.NotFound($"Gym '{gymId}' or owner was not found."));
        }

        var dto = new GymContactDto(
            GymId: owner.Gym.Id,
            GymName: owner.Gym.Name,
            GymEmail: owner.Gym.Email,
            OwnerName: $"{owner.FirstName} {owner.LastName}".Trim(),
            OwnerEmail: owner.Email);

        return Ok(ApiResponse<GymContactDto>.Ok(dto));
    }
}
