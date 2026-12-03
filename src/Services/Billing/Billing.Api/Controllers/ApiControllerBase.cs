using GymPlatform.Common.Responses;
using Microsoft.AspNetCore.Mvc;

namespace Billing.Api.Controllers;

public abstract class ApiControllerBase : ControllerBase
{
    protected IActionResult FromResult<T>(ApiResponse<T> result)
    {
        if (result.Success)
        {
            return Ok(result);
        }

        return result.ErrorType switch
        {
            ErrorType.NotFound => NotFound(result),
            ErrorType.Unauthorized => Unauthorized(result),
            ErrorType.Forbidden => StatusCode(403, result),
            ErrorType.Conflict => Conflict(result),
            _ => BadRequest(result)
        };
    }
}
