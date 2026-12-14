namespace Orquestra.Application.UseCases.CompanyInvoices.ConfirmPayment;

public interface IConfirmMercadoPagoPayment
{
    Task Execute(string resourceId, string resourceType, CancellationToken cancellationToken = default);
}