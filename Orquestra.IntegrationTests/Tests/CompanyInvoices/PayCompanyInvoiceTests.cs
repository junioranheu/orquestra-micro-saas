using Microsoft.AspNetCore.Http;
using Orquestra.Application.UseCases.CompanyInvoices.Pay;
using Orquestra.Application.UseCases.CompanyUsers.CheckIfUserIsLinked;
using Orquestra.Application.UseCases.CompanyUsers.GetAllByCompanyId;
using Orquestra.Domain.Entities;
using Orquestra.Infrastructure.Data;
using Orquestra.Infrastructure.Services.Env;
using Orquestra.Infrastructure.Services.MercadoPago;
using Orquestra.IntegrationTests.Fixtures;
using Orquestra.IntegrationTests.Fixtures.Mocks;
using Moq;

namespace Orquestra.IntegrationTests.Tests.CompanyInvoices;

public sealed class PayCompanyInvoiceTests
{
    [Fact]
    public async Task Execute_ShouldNotActivatePlanWithoutPaymentGateway()
    {
        Context context = Fixture.CreateContext();
        User adminUser = UserMock.Create();

        IHttpContextAccessor httpContextAccessor = Fixture.CreateIHttpContextAccessor(adminUser);
        GetAllCompanyUserByCompanyId getCompanyUserByCompanyId = new(context);
        CheckIfUserIsLinkedCompanyUser checkIfUserIsLinked = new(getCompanyUserByCompanyId, httpContextAccessor);
        PayCompanyInvoice sut = new(
            context,
            checkIfUserIsLinked,
            Mock.Of<IMercadoPagoService>(),
            Mock.Of<IEnvService>()
        );

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            sut.Execute(adminUser.UserId, Guid.NewGuid())
        );
    }
}
