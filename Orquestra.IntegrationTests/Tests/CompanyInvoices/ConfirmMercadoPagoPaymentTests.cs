using Moq;
using Orquestra.Application.UseCases.CompanyInvoices.ConfirmPayment;
using Orquestra.Domain.Entities;
using Orquestra.Domain.Enums;
using Orquestra.Infrastructure.Data;
using Orquestra.Infrastructure.Services.MercadoPago;
using Orquestra.IntegrationTests.Fixtures;

namespace Orquestra.IntegrationTests.Tests.CompanyInvoices;

public sealed class ConfirmMercadoPagoPaymentTests
{
    [Fact]
    public async Task Execute_ShouldActivateCompany_WhenPaymentIsApproved()
    {
        Context context = Fixture.CreateContext();

        Company company = new()
        {
            CompanyId = Guid.NewGuid(),
            Name = "Empresa aprovada",
            Email = "empresa@teste.com",
            CompanySituation = CompanySituationEnum.PendingPayment,
            PlanType = PlanTypeEnum.Free,
            Status = true
        };

        CompanyInvoice invoice = new()
        {
            CompanyInvoiceId = Guid.NewGuid(),
            CompanyId = company.CompanyId,
            PlanType = PlanTypeEnum.Premium,
            Amount = 34.99m,
            CompanyInvoiceSituation = CompanyInvoiceSituationEnum.Pending,
            Status = true
        };

        await Fixture.Save(context, company);
        await Fixture.Save(context, invoice);

        Mock<IMercadoPagoService> mercadoPago = new();
        mercadoPago.Setup(x => x.GetPayment(invoice.CompanyInvoiceId.ToString(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MercadoPagoPaymentOutput
            {
                Id = invoice.CompanyInvoiceId.ToString(),
                Status = "approved",
                ExternalReference = invoice.CompanyInvoiceId.ToString()
            });

        ConfirmMercadoPagoPayment sut = new(context, mercadoPago.Object);

        await sut.Execute(invoice.CompanyInvoiceId.ToString(), "payment");

        CompanyInvoice? updatedInvoice = await context.CompanyInvoices.FindAsync(invoice.CompanyInvoiceId);
        Company? updatedCompany = await context.Companies.FindAsync(company.CompanyId);

        Assert.NotNull(updatedInvoice);
        Assert.NotNull(updatedCompany);
        Assert.Equal(CompanyInvoiceSituationEnum.Paid, updatedInvoice.CompanyInvoiceSituation);
        Assert.Equal("approved", updatedInvoice.MercadoPagoStatus);
        Assert.Equal(CompanySituationEnum.Approved, updatedCompany.CompanySituation);
        Assert.Equal(PlanTypeEnum.Premium, updatedCompany.PlanType);
        Assert.NotNull(updatedCompany.PlanStartDate);
        Assert.True(updatedCompany.PlanEndDate > updatedCompany.PlanStartDate);
    }

    [Fact]
    public async Task Execute_ShouldNotActivateCompany_WhenPaymentIsPending()
    {
        Context context = Fixture.CreateContext();

        Company company = new()
        {
            CompanyId = Guid.NewGuid(),
            Name = "Empresa pendente",
            Email = "pendente@teste.com",
            CompanySituation = CompanySituationEnum.PendingPayment,
            PlanType = PlanTypeEnum.Free,
            Status = true
        };

        CompanyInvoice invoice = new()
        {
            CompanyInvoiceId = Guid.NewGuid(),
            CompanyId = company.CompanyId,
            PlanType = PlanTypeEnum.Basic,
            CompanyInvoiceSituation = CompanyInvoiceSituationEnum.Pending,
            Status = true
        };

        await Fixture.Save(context, company);
        await Fixture.Save(context, invoice);

        Mock<IMercadoPagoService> mercadoPago = new();
        mercadoPago.Setup(x => x.GetPayment(invoice.CompanyInvoiceId.ToString(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MercadoPagoPaymentOutput
            {
                Id = invoice.CompanyInvoiceId.ToString(),
                Status = "pending",
                ExternalReference = invoice.CompanyInvoiceId.ToString()
            });

        ConfirmMercadoPagoPayment sut = new(context, mercadoPago.Object);

        await sut.Execute(invoice.CompanyInvoiceId.ToString(), "payment");

        CompanyInvoice? unchangedInvoice = await context.CompanyInvoices.FindAsync(invoice.CompanyInvoiceId);
        Company? unchangedCompany = await context.Companies.FindAsync(company.CompanyId);

        Assert.NotNull(unchangedInvoice);
        Assert.NotNull(unchangedCompany);
        Assert.Equal(CompanyInvoiceSituationEnum.Pending, unchangedInvoice.CompanyInvoiceSituation);
        Assert.Equal(CompanySituationEnum.PendingPayment, unchangedCompany.CompanySituation);
        Assert.Equal(PlanTypeEnum.Free, unchangedCompany.PlanType);
    }
}