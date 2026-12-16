using System.Security.Claims;
using CheckChildcareEligibility.Admin.Authorization;
using CheckChildcareEligibility.Admin.Domain.DfeSignIn;
using CheckChildcareEligibility.Admin.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Moq;

namespace CheckChildcareEligibility.Admin.Tests.Authorization;

[TestFixture]
internal class MefcsLocalAuthorityAuthorizationHandlerTests
{
    private static ClaimsPrincipal CreatePrincipal(string organisationName)
    {
        var organisationId = Guid.NewGuid();
        var claims = new List<Claim>
        {
            new($"http://schemas.xmlsoap.org/ws/2005/05/identity/claims/{ClaimConstants.NameIdentifier}", "user123"),
            new("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress", "test@example.com"),
            new("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/givenname", "Test"),
            new("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/surname", "User"),
            new(ClaimConstants.Organisation, $"{{\"id\":\"{organisationId}\",\"name\":\"Organisation\",\"category\":{{\"id\":2,\"name\":\"{organisationName}\"}}}}")
        };

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
    }

    [Test]
    public async Task AuthorizedLocalAuthority_Succeeds_And_CachesClaims()
    {
        var principal = CreatePrincipal("Local Authority");
        var organisationId = DfeSignInExtensions.GetDfeClaims(principal.Claims)!.Organisation!.Id;
        var dfeApi = new Mock<IDfeSignInApiService>();
        dfeApi.Setup(x => x.GetUserRolesAsync("user123", organisationId))
            .ReturnsAsync(new List<Role> { new() { Code = "mefcsLocalAuthority" } });
        var handler = new MefcsLocalAuthorityAuthorizationHandler(dfeApi.Object);
        var requirement = new MefcsLocalAuthorityRequirement();
        var httpContext = new DefaultHttpContext { User = principal };
        var context = new AuthorizationHandlerContext(
            new[] { requirement },
            principal,
            httpContext);

        await handler.HandleAsync(context);

        context.HasSucceeded.Should().BeTrue();
        httpContext.Items[MefcsLocalAuthorityAuthorizationHandler.DfeClaimsItem].Should().BeOfType<DfeClaims>();
    }

    [Test]
    public async Task NonLocalAuthority_IsRejected()
    {
        var principal = CreatePrincipal("School");
        var dfeApi = new Mock<IDfeSignInApiService>();
        var handler = new MefcsLocalAuthorityAuthorizationHandler(dfeApi.Object);
        var requirement = new MefcsLocalAuthorityRequirement();
        var httpContext = new DefaultHttpContext { User = principal };
        var context = new AuthorizationHandlerContext(
            new[] { requirement },
            principal,
            httpContext);

        await handler.HandleAsync(context);

        context.HasFailed.Should().BeTrue();
        httpContext.Items[MefcsLocalAuthorityAuthorizationHandler.AuthorizationFailureReasonItem]
            .Should().Be(MefcsLocalAuthorityAuthorizationHandler.UnauthorizedOrganization);
    }

    [Test]
    public async Task LocalAuthorityWithoutRole_IsRejected()
    {
        var principal = CreatePrincipal("Local Authority");
        var organisationId = DfeSignInExtensions.GetDfeClaims(principal.Claims)!.Organisation!.Id;
        var dfeApi = new Mock<IDfeSignInApiService>();
        dfeApi.Setup(x => x.GetUserRolesAsync("user123", organisationId))
            .ReturnsAsync(new List<Role>());
        var handler = new MefcsLocalAuthorityAuthorizationHandler(dfeApi.Object);
        var requirement = new MefcsLocalAuthorityRequirement();
        var httpContext = new DefaultHttpContext { User = principal };
        var context = new AuthorizationHandlerContext(
            new[] { requirement },
            principal,
            httpContext);

        await handler.HandleAsync(context);

        context.HasFailed.Should().BeTrue();
        httpContext.Items[MefcsLocalAuthorityAuthorizationHandler.AuthorizationFailureReasonItem]
            .Should().Be(MefcsLocalAuthorityAuthorizationHandler.UnauthorizedRole);
    }
}
