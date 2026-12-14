namespace Orquestra.Application.UseCases.CompanyInvoices.Pay;

public interface IPayCompanyInvoice
{
    Task<string> Execute(Guid userIdAuth, Guid companyInvoiceId);
}