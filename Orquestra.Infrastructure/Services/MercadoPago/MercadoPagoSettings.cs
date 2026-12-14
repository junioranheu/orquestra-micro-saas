namespace Orquestra.Infrastructure.Services.MercadoPago;

public sealed class MercadoPagoSettings
{
    public string AccessToken { get; set; } = string.Empty;
    public string WebhookSecret { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://api.mercadopago.com";
}