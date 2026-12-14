using Microsoft.Extensions.Options;
using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Orquestra.Infrastructure.Services.MercadoPago;

public sealed class MercadoPagoService(HttpClient httpClient, IOptions<MercadoPagoSettings> options) : IMercadoPagoService
{
    private readonly MercadoPagoSettings _settings = options.Value;

    public async Task<MercadoPagoPreapprovalOutput?> CreatePreapproval(MercadoPagoPreapprovalInput input, CancellationToken cancellationToken = default)
    {
        if (input.UseSandbox)
        {
            UriBuilder sandboxRedirect = new(input.BackUrl);
            string query = sandboxRedirect.Query.TrimStart('?');
            sandboxRedirect.Query = string.IsNullOrEmpty(query) ? "sandbox=true" : $"{query}&sandbox=true";

            return new MercadoPagoPreapprovalOutput
            {
                Id = $"sandbox-{Guid.NewGuid():N}",
                Status = "sandbox",
                ExternalReference = input.ExternalReference,
                SandboxInitPoint = sandboxRedirect.Uri.ToString()
            };
        }

        ConfigureHttpClient();

        MercadoPagoPreapprovalRequest request = new()
        {
            Reason = input.Reason,
            ExternalReference = input.ExternalReference,
            BackUrl = input.BackUrl,
            PayerEmail = input.PayerEmail,
            AutoRecurring = new MercadoPagoAutoRecurring
            {
                Frequency = 1,
                FrequencyType = "months",
                TransactionAmount = input.TransactionAmount,
                CurrencyId = "BRL"
            }
        };

        HttpResponseMessage response = await httpClient.PostAsJsonAsync(
            "/preapproval",
            request,
            cancellationToken
        );

        string content = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Mercado Pago recusou a assinatura: {content}");
        }

        MercadoPagoPreapprovalResponse? output = JsonSerializer.Deserialize<MercadoPagoPreapprovalResponse>(
            content,
            MercadoPagoJson.Options
        );

        return output is null ? null : new MercadoPagoPreapprovalOutput
        {
            Id = output.Id,
            Status = output.Status,
            ExternalReference = output.ExternalReference,
            InitPoint = output.InitPoint,
            SandboxInitPoint = output.SandboxInitPoint
        };
    }

    public async Task<MercadoPagoPreapprovalOutput?> GetPreapproval(string preapprovalId, CancellationToken cancellationToken = default)
    {
        ConfigureHttpClient();

        MercadoPagoPreapprovalResponse? output = await httpClient.GetFromJsonAsync<MercadoPagoPreapprovalResponse>(
            $"/preapproval/{Uri.EscapeDataString(preapprovalId)}",
            MercadoPagoJson.Options,
            cancellationToken
        );

        return output is null ? null : new MercadoPagoPreapprovalOutput
        {
            Id = output.Id,
            Status = output.Status,
            ExternalReference = output.ExternalReference,
            InitPoint = output.InitPoint,
            SandboxInitPoint = output.SandboxInitPoint
        };
    }

    public async Task<MercadoPagoPaymentOutput?> GetPayment(string paymentId, CancellationToken cancellationToken = default)
    {
        ConfigureHttpClient();

        MercadoPagoPaymentResponse? output = await httpClient.GetFromJsonAsync<MercadoPagoPaymentResponse>(
            $"/v1/payments/{Uri.EscapeDataString(paymentId)}",
            MercadoPagoJson.Options,
            cancellationToken
        );

        return output is null ? null : new MercadoPagoPaymentOutput
        {
            Id = output.Id.ToString(CultureInfo.InvariantCulture),
            Status = output.Status,
            ExternalReference = output.ExternalReference
        };
    }

    private void ConfigureHttpClient()
    {
        string accessToken = Environment.GetEnvironmentVariable("MERCADO_PAGO_ACCESS_TOKEN") ?? _settings.AccessToken;

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            throw new InvalidOperationException("Mercado Pago Access Token não configurado.");
        }

        httpClient.BaseAddress = new Uri(_settings.BaseUrl.TrimEnd('/') + "/");
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    private sealed class MercadoPagoPreapprovalRequest
    {
        [JsonPropertyName("reason")]
        public required string Reason { get; init; }
        [JsonPropertyName("external_reference")]
        public required string ExternalReference { get; init; }
        [JsonPropertyName("back_url")]
        public required string BackUrl { get; init; }
        [JsonPropertyName("payer_email")]
        public required string PayerEmail { get; init; }
        [JsonPropertyName("auto_recurring")]
        public required MercadoPagoAutoRecurring AutoRecurring { get; init; }
    }

    private sealed class MercadoPagoAutoRecurring
    {
        [JsonPropertyName("frequency")]
        public int Frequency { get; init; }
        [JsonPropertyName("frequency_type")]
        public required string FrequencyType { get; init; }
        [JsonPropertyName("transaction_amount")]
        public decimal TransactionAmount { get; init; }
        [JsonPropertyName("currency_id")]
        public required string CurrencyId { get; init; }
    }

    private sealed class MercadoPagoPreapprovalResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; init; } = string.Empty;
        [JsonPropertyName("status")]
        public string Status { get; init; } = string.Empty;
        [JsonPropertyName("external_reference")]
        public string ExternalReference { get; init; } = string.Empty;
        [JsonPropertyName("init_point")]
        public string InitPoint { get; init; } = string.Empty;
        [JsonPropertyName("sandbox_init_point")]
        public string SandboxInitPoint { get; init; } = string.Empty;
    }

    private sealed class MercadoPagoPaymentResponse
    {
        [JsonPropertyName("id")]
        public long Id { get; init; }
        [JsonPropertyName("status")]
        public string Status { get; init; } = string.Empty;
        [JsonPropertyName("external_reference")]
        public string ExternalReference { get; init; } = string.Empty;
    }
}

internal static class MercadoPagoJson
{
    internal static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true
    };
}