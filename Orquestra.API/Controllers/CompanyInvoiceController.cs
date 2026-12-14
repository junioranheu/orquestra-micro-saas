using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Orquestra.API.Filters;
using Orquestra.Application.UseCases.CompanyInvoices.ConfirmPayment;
using Orquestra.Application.UseCases.CompanyInvoices.Get;
using Orquestra.Application.UseCases.CompanyInvoices.Pay;
using Orquestra.Application.UseCases.Shared;
using Orquestra.Domain.Entities;
using Orquestra.Domain.Enums;
using Orquestra.Infrastructure.Services.MercadoPago;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Orquestra.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CompanyInvoiceController(
    IGetCompanyInvoice get,
    IPayCompanyInvoice pay,
    IConfirmMercadoPagoPayment confirmMercadoPago,
    IOptions<MercadoPagoSettings> mercadoPagoOptions
) : BaseController<CompanyInvoiceController>
{
    private readonly IGetCompanyInvoice _get = get;
    private readonly IPayCompanyInvoice _pay = pay;
    private readonly IConfirmMercadoPagoPayment _confirmMercadoPago = confirmMercadoPago;
    private readonly MercadoPagoSettings _mercadoPagoOptions = mercadoPagoOptions.Value;

    [AuthorizeFilter(modules: [ModuleEnum.Invoice])]
    [HttpGet]
    public async Task<ActionResult> Get([FromQuery] PaginationInput paginationInput, Guid companyId, CompanyInvoiceSituationEnum? companyInvoiceSituationEnum)
    {
        Guid userIdAuth = GetUserIdAuth(throwExceptionIfNotAuth: true);
        (IEnumerable<CompanyInvoice> output, int count) = await _get.Execute(paginationInput, userIdAuth, companyId, companyInvoiceSituationEnum);

        return Ok(new { output, count });
    }

    [AuthorizeFilter(modules: [ModuleEnum.Invoice])]
    [HttpPut("Pay/{companyInvoiceId}")]
    public async Task<IActionResult> Pay(Guid companyInvoiceId)
    {
        Guid userIdAuth = GetUserIdAuth(throwExceptionIfNotAuth: true);
        string checkoutUrl = await _pay.Execute(userIdAuth, companyInvoiceId);

        return Ok(new { checkoutUrl });
    }

    [AllowAnonymous]
    [HttpPost("MercadoPago/Webhook")]
    public async Task<IActionResult> MercadoPagoWebhook([FromBody] JsonElement payload, CancellationToken cancellationToken)
    {
        string resourceType = payload.TryGetProperty("type", out JsonElement type) ?
             type.GetString() ?? string.Empty :
            string.Empty;

        string resourceId = payload.TryGetProperty("data", out JsonElement data) &&
             data.TryGetProperty("id", out JsonElement id) ? id.ToString() : string.Empty;

        if (string.IsNullOrWhiteSpace(resourceId))
        {
            return Ok();
        }

        if (!IsMercadoPagoSignatureValid(resourceId))
        {
            return Unauthorized();
        }

        await _confirmMercadoPago.Execute(resourceId, resourceType, cancellationToken);

        return Ok();
    }

    private bool IsMercadoPagoSignatureValid(string resourceId)
    {
        string webhookSecret = Environment.GetEnvironmentVariable("MERCADO_PAGO_WEBHOOK_SECRET") ?? _mercadoPagoOptions.WebhookSecret;

        if (string.IsNullOrWhiteSpace(webhookSecret))
        {
            return false;
        }

        string? signature = Request.Headers["X-Signature"];
        string? requestId = Request.Headers["X-Request-Id"];

        if (string.IsNullOrWhiteSpace(signature) || string.IsNullOrWhiteSpace(requestId))
        {
            return false;
        }

        Dictionary<string, string> parts = signature.Split(',').
            Select(x => x.Split('=', 2)).
            Where(x => x.Length == 2).
            ToDictionary(x => x[0].Trim(), x => x[1].Trim());

        if (!parts.TryGetValue("ts", out string? ts) || !parts.TryGetValue("v1", out string? v1))
        {
            return false;
        }

        string manifest = $"id:{resourceId};request-id:{requestId};ts:{ts};";
        byte[] key = Encoding.UTF8.GetBytes(webhookSecret);
        byte[] data = Encoding.UTF8.GetBytes(manifest);

        using HMACSHA256 hmac = new(key);
        string generated = Convert.ToHexString(hmac.ComputeHash(data)).ToLowerInvariant();

        bool output = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(generated),
            Encoding.UTF8.GetBytes(v1.ToLowerInvariant())
        );

        return output;
    }
}