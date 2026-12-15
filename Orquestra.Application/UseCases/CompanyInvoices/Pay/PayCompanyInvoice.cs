using Microsoft.EntityFrameworkCore;
using Orquestra.Application.UseCases.CompanyUsers.CheckIfUserIsLinked;
using Orquestra.Domain.Consts;
using Orquestra.Domain.Entities;
using Orquestra.Domain.Enums;
using Orquestra.Infrastructure.Data;
using Orquestra.Infrastructure.Services.Env;
using Orquestra.Infrastructure.Services.MercadoPago;
using static Orquestra.Utils.Fixtures.Get;

namespace Orquestra.Application.UseCases.CompanyInvoices.Pay;

public sealed class PayCompanyInvoice(
    Context context,
    ICheckIfUserIsLinkedCompanyUser checkIfUserIsLinkedCompanyUser,
    IMercadoPagoService mercadoPago,
    IEnvService env
) : IPayCompanyInvoice
{
    private const bool UseSandbox = false;

    public async Task<string> Execute(Guid userIdAuth, Guid companyInvoiceId)
    {
        CompanyInvoice invoice = await context.CompanyInvoices.
            Where(x => x.CompanyInvoiceId == companyInvoiceId && x.Status).
            FirstOrDefaultAsync() ?? throw new KeyNotFoundException(SystemConsts.Warnings.NotFoundCompanyInvoice);

        await checkIfUserIsLinkedCompanyUser.Execute(
            companyId: invoice.CompanyId,
            userId: userIdAuth,
            needCompanyAdmin: true
        );

        if (invoice.CompanyInvoiceSituation != CompanyInvoiceSituationEnum.Pending)
        {
            throw new InvalidOperationException("Apenas faturas pendentes podem gerar uma assinatura.");
        }

        Company company = await context.Companies.AsNoTracking().
            Where(x => x.CompanyId == invoice.CompanyId).
            FirstOrDefaultAsync() ?? throw new KeyNotFoundException(SystemConsts.Warnings.NotFoundCompany);

        string backUrl = $"{env.GetUrls().UrlFrontend}/empresa/planos-e-faturas?payment=mp";
        bool useSandbox = UseSandbox && !env.IsProduction();

        MercadoPagoPreapprovalOutput? preapproval = await mercadoPago.CreatePreapproval(
            new MercadoPagoPreapprovalInput
            {
                Reason = $"Plano {GetEnumDesc(invoice.PlanType)} - {SystemConsts.App.NameApp}",
                TransactionAmount = invoice.Amount,
                PayerEmail = company.Email,
                ExternalReference = invoice.CompanyInvoiceId.ToString(),
                BackUrl = backUrl,
                UseSandbox = useSandbox
            }
        ) ?? throw new InvalidOperationException("Mercado Pago não retornou o endereço do Checkout.");

        string checkoutUrl = useSandbox ? preapproval.SandboxInitPoint : preapproval.InitPoint;

        if (string.IsNullOrWhiteSpace(checkoutUrl))
        {
            string checkoutType = useSandbox ? "Checkout Sandbox" : "Checkout";
            throw new InvalidOperationException($"Mercado Pago não retornou o endereço do {checkoutType}.");
        }

        invoice.MercadoPagoPreapprovalId = preapproval.Id;
        invoice.MercadoPagoStatus = useSandbox ? "approved" : preapproval.Status;

        if (useSandbox)
        {
            DateTime planStartDate = GetDate();
            invoice.CompanyInvoiceSituation = CompanyInvoiceSituationEnum.Paid;
            company.CompanySituation = CompanySituationEnum.Approved;
            company.PlanType = invoice.PlanType;
            company.PlanStartDate = planStartDate;
            company.PlanEndDate = planStartDate.AddDays(SystemConsts.Time.PlanDurationDays);
            context.Update(company);
        }

        context.Update(invoice);
        await context.SaveChangesAsync();

        return checkoutUrl;
    }
}