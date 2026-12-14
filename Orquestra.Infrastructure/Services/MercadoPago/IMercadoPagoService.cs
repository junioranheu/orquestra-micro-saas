namespace Orquestra.Infrastructure.Services.MercadoPago;

public interface IMercadoPagoService
{
    Task<MercadoPagoPreapprovalOutput?> CreatePreapproval(MercadoPagoPreapprovalInput input, CancellationToken cancellationToken = default);
    Task<MercadoPagoPreapprovalOutput?> GetPreapproval(string preapprovalId, CancellationToken cancellationToken = default);
    Task<MercadoPagoPaymentOutput?> GetPayment(string paymentId, CancellationToken cancellationToken = default);
}

public sealed class MercadoPagoPreapprovalInput
{
    public required string Reason { get; init; }
    public required decimal TransactionAmount { get; init; }
    public required string PayerEmail { get; init; }
    public required string ExternalReference { get; init; }
    public required string BackUrl { get; init; }
    public bool UseSandbox { get; init; }
}

public sealed class MercadoPagoPreapprovalOutput
{
    public string Id { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string ExternalReference { get; init; } = string.Empty;
    public string InitPoint { get; init; } = string.Empty;
    public string SandboxInitPoint { get; init; } = string.Empty;
}

public sealed class MercadoPagoPaymentOutput
{
    public string Id { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string ExternalReference { get; init; } = string.Empty;
}