using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Billing.Application.Interfaces.Services;
using GymPlatform.Common.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Billing.Api.Controllers;

[ApiController]
[Route("api/webhooks")]
public class WebhooksController : ApiControllerBase
{
    private readonly IRazorpayWebhookService _webhookService;

    public WebhooksController(IRazorpayWebhookService webhookService)
    {
        _webhookService = webhookService;
    }

    [HttpPost("razorpay")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
    [ProducesResponseType(typeof(ApiResponse<bool>), 400)]
    [ProducesResponseType(typeof(ApiResponse<bool>), 401)]
    public async Task<IActionResult> HandleRazorpayWebhook(CancellationToken cancellationToken)
    {
        Request.EnableBuffering();

        string rawPayload;
        using (var reader = new StreamReader(
            Request.Body,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: false,
            leaveOpen: true))
        {
            rawPayload = await reader.ReadToEndAsync(cancellationToken);
        }

        if (Request.Body.CanSeek)
        {
            Request.Body.Position = 0;
        }

        var signature = Request.Headers["X-Razorpay-Signature"].ToString();
        var eventId = Request.Headers["X-Razorpay-Event-Id"].ToString();

        var result = await _webhookService.ProcessWebhookAsync(
            rawPayload,
            signature,
            eventId,
            cancellationToken);

        return FromResult(result);
    }
}
