using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using GymPlatform.Common.Responses;
using Microsoft.Extensions.Logging;
using Notifications.Application.DTOs;
using Notifications.Application.Interfaces;

namespace Notifications.Infrastructure.Clients;

public class IdentityGymContactClient : IGymContactClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<IdentityGymContactClient> _logger;

    public IdentityGymContactClient(HttpClient httpClient, ILogger<IdentityGymContactClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<GymContactDto?> GetGymContactAsync(
        Guid gymId,
        CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetAsync($"api/internal/gyms/{gymId}/contact", cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning(
                "Identity service returned {StatusCode} when fetching contact for Gym {GymId}.",
                response.StatusCode, gymId);
            return null;
        }

        var apiResponse = await response.Content.ReadFromJsonAsync<ApiResponse<GymContactDto>>(cancellationToken);
        return apiResponse?.Success == true ? apiResponse.Data : null;
    }
}
