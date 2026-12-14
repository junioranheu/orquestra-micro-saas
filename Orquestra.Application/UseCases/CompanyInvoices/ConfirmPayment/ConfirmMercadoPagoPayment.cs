using Microsoft.EntityFrameworkCore;
using Orquestra.Domain.Consts;
using Orquestra.Domain.Entities;
using Orquestra.Domain.Enums;
using Orquestra.Infrastructure.Data;
using Orquestra.Infrastructure.Services.MercadoPago;
using static Orquestra.Utils.Fixtures.Get;

namespace Orquestra.Application.UseCases.CompanyInvoices.ConfirmPayment;

public sealed class ConfirmMercadoPagoPayment(
    Context context,
    IMercadoPagoService mercadoPago
) : IConfirmMercadoPagoPayment
{
    public async Task Execute(string resourceId, string resourceType, CancellationToken cancellationToken = default)
    {
        string externalReference;
        string status;

        if (resourceType.Equals("preapproval", StringComparison.OrdinalIgnoreCase) || resourceType.Equals("subscription_preapproval", StringComparison.OrdinalIgnoreCase))
        {
            MercadoPagoPreapprovalOutput? preapproval = await mercadoPago.GetPreapproval(resourceId, cancellationToken);

            if (preapproval is null)
            {
                return;
            }

            externalReference = preapproval.ExternalReference;
            status = preapproval.Status;
        }
        else if (resourceType.Equals("payment", StringComparison.OrdinalIgnoreCase))
        {
            MercadoPagoPaymentOutput? payment = await mercadoPago.GetPayment(resourceId, cancellationToken);

            if (payment is null)
            {
                return;
            }

            externalReference = payment.ExternalReference;
            status = payment.Status;
        }
        else
        {
            return;
        }

        if (!Guid.TryParse(externalReference, out Guid invoiceId))
        {
            return;
        }

        bool isPaid = status.Equals("authorized", StringComparison.OrdinalIgnoreCase)  || status.Equals("approved", StringComparison.OrdinalIgnoreCase);

        if (!isPaid)
        {
            return;
        }

        CompanyInvoice? invoice = await context.CompanyInvoices.
            Where(x => x.CompanyInvoiceId == invoiceId && x.Status).
            FirstOrDefaultAsync(cancellationToken);

        if (invoice is null)
        {
            return;
        }

        Company? company = await context.Companies.
            Where(x => x.CompanyId == invoice.CompanyId).
            FirstOrDefaultAsync(cancellationToken);

        if (company is null)
        {
            return;
        }

        invoice.CompanyInvoiceSituation = CompanyInvoiceSituationEnum.Paid;
        invoice.MercadoPagoStatus = status.ToLowerInvariant();
        company.CompanySituation = CompanySituationEnum.Approved;
        company.PlanType = invoice.PlanType;
        company.PlanStartDate = GetDate();
        company.PlanEndDate = GetDate().AddDays(SystemConsts.Time.PlanDurationDays);

        context.Update(invoice);
        context.Update(company);

        await context.SaveChangesAsync(cancellationToken);
    }
}