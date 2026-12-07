using System;
using System.Threading;
using System.Threading.Tasks;
using Billing.Application.DTOs.Invoices;
using Billing.Application.Interfaces.Services;
using GymPlatform.Common.Responses;
using GymPlatform.Common.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Billing.Api.Controllers;

[ApiController]
[Route("api/billing")]
public class InvoicesController : ApiControllerBase
{
    private readonly IBillingInvoiceService _invoiceService;

    public InvoicesController(IBillingInvoiceService invoiceService)
    {
        _invoiceService = invoiceService;
    }

    [HttpGet("invoices")]
    [Authorize(Roles = "2,3")]
    [ProducesResponseType(typeof(ApiResponse<PagedInvoicesResultDto>), 200)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetInvoices(
        [FromQuery] GetInvoicesRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetGymId(out var gymId))
        {
            return Unauthorized(ApiResponse<PagedInvoicesResultDto>.Unauthorized("Missing or invalid gym identity claim."));
        }

        var result = await _invoiceService.GetInvoicesAsync(gymId, request, cancellationToken);
        return FromResult(result);
    }

    [HttpGet("invoices/{id:guid}")]
    [Authorize(Roles = "2,3")]
    [ProducesResponseType(typeof(ApiResponse<InvoiceDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<InvoiceDto>), 404)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> GetInvoiceById(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetGymId(out var gymId))
        {
            return Unauthorized(ApiResponse<InvoiceDto>.Unauthorized("Missing or invalid gym identity claim."));
        }

        var result = await _invoiceService.GetInvoiceByIdAsync(gymId, id, cancellationToken);
        return FromResult(result);
    }

    [HttpPost("payment-links")]
    [Authorize(Roles = "2,3")]
    [ProducesResponseType(typeof(ApiResponse<InvoiceDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<InvoiceDto>), 400)]
    [ProducesResponseType(typeof(ApiResponse<InvoiceDto>), 404)]
    [ProducesResponseType(typeof(ApiResponse<InvoiceDto>), 409)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> CreateOrResendPaymentLink(
        [FromBody] CreateOrResendPaymentLinkRequestDto request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetGymId(out var gymId))
        {
            return Unauthorized(ApiResponse<InvoiceDto>.Unauthorized("Missing or invalid gym identity claim."));
        }

        var result = await _invoiceService.CreateOrResendPaymentLinkAsync(
            gymId,
            User.GetUserId(),
            request,
            cancellationToken);

        return FromResult(result);
    }

    [HttpPost("invoices/{id:guid}/sync")]
    [Authorize(Roles = "2,3")]
    [ProducesResponseType(typeof(ApiResponse<InvoiceDto>), 200)]
    [ProducesResponseType(typeof(ApiResponse<InvoiceDto>), 400)]
    [ProducesResponseType(typeof(ApiResponse<InvoiceDto>), 404)]
    [ProducesResponseType(401)]
    public async Task<IActionResult> SyncInvoicePaymentStatus(
        [FromRoute] Guid id,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetGymId(out var gymId))
        {
            return Unauthorized(ApiResponse<InvoiceDto>.Unauthorized("Missing or invalid gym identity claim."));
        }

        var result = await _invoiceService.SyncInvoicePaymentStatusAsync(gymId, id, cancellationToken);
        return FromResult(result);
    }
}
