using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Moq;
using Orquestra.API.Filters;
using Orquestra.Application.UseCases.CompanyUsers.GetCurrentMain;
using Orquestra.Application.UseCases.Auth.Shared;
using Orquestra.Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace Orquestra.UnitTests.Tests.API;

public sealed class AuthorizationTests
{
    [Fact]
    public async Task AuthorizeFilter_RejectsUnauthenticatedRequest()
    {
        Mock<IGetCurrentMainCompanyUser> currentUser = new();
        AuthorizeFilter filter = new([], [], currentUser.Object);
        AuthorizationFilterContext context = CreateContext(authenticated: false);

        await filter.OnAuthorizationAsync(context);

        Assert.IsType<UnauthorizedResult>(context.Result);
        currentUser.Verify(x => x.GetCurrentModules(It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task AuthorizeFilter_RejectsRequestWithoutRequiredModule()
    {
        Guid userId = Guid.NewGuid();
        Mock<IGetCurrentMainCompanyUser> currentUser = new();
        currentUser.Setup(x => x.GetCurrentModules(userId))
            .ReturnsAsync((Array.Empty<ModuleEnum>(), new List<string>()));
        AuthorizeFilter filter = new([], [ModuleEnum.Client], currentUser.Object);
        AuthorizationFilterContext context = CreateContext(userId, authenticated: true);

        await filter.OnAuthorizationAsync(context);

        Assert.Equal(StatusCodes.Status403Forbidden, ((ObjectResult)context.Result!).StatusCode);
    }

    [Fact]
    public async Task AuthorizeFilter_AllowsRequestWithRequiredModule()
    {
        Guid userId = Guid.NewGuid();
        Mock<IGetCurrentMainCompanyUser> currentUser = new();
        currentUser.Setup(x => x.GetCurrentModules(userId))
            .ReturnsAsync(([ModuleEnum.Client], new List<string>()));
        AuthorizeFilter filter = new([], [ModuleEnum.Client], currentUser.Object);
        AuthorizationFilterContext context = CreateContext(userId, authenticated: true);

        await filter.OnAuthorizationAsync(context);

        Assert.Null(context.Result);
    }

    [Fact]
    public void AuthInput_RejectsInvalidEmailAndShortPassword()
    {
        AuthInput input = new() { Email = "not-an-email", Password = "short" };
        List<ValidationResult> validationResults = [];

        bool isValid = Validator.TryValidateObject(input, new ValidationContext(input), validationResults, validateAllProperties: true);

        Assert.False(isValid);
        Assert.Equal(2, validationResults.Count);
    }

    private static AuthorizationFilterContext CreateContext(Guid? userId = null, bool authenticated = false)
    {
        DefaultHttpContext httpContext = new();
        if (authenticated)
        {
            ClaimsIdentity identity = new(
            [
                new Claim(ClaimTypes.NameIdentifier, userId!.Value.ToString()),
                new Claim(ClaimTypes.Role, UserRoleEnum.Common.ToString())
            ],
            authenticationType: "test");
            httpContext.User = new ClaimsPrincipal(identity);
        }

        ActionContext actionContext = new(httpContext, new RouteData(), new ActionDescriptor());
        return new AuthorizationFilterContext(actionContext, new List<IFilterMetadata>());
    }
}
