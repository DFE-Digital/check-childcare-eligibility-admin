using CheckChildcareEligibility.Admin.Domain.Constants;
using CheckChildcareEligibility.Admin.Domain.DfeSignIn;
using CheckChildcareEligibility.Admin.Gateways.Interfaces;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.FeatureManagement;
using Moq;

namespace CheckChildcareEligibility.Admin.Tests.Gateways;

[TestFixture]
public class MenuProviderTests
{
    [TestCase("894", "mefcsLocalAuthority", true)]
    [TestCase("352", "MEFCSLOCALAUTHORITY", true)]
    [TestCase("894", "mefcsLocalAuthority", false)]
    [TestCase("352", "MEFCSLOCALAUTHORITY", false)]
    public async Task LocalAuthorityMenu_ShowsReportsOnlyWhenReportsEnabled(
        string establishmentNumber, string roleCode, bool enabled)
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var features = new Mock<IFeatureManager>();
        features.Setup(manager => manager.IsEnabledAsync(Features.Reports)).ReturnsAsync(enabled);
        var provider = new MenuProvider(cache, features.Object);
        var claims = new DfeClaims
        {
            Organisation = new Organisation { EstablishmentNumber = establishmentNumber },
            Roles = { new Role { Code = "otherRole" }, new Role { Code = roleCode } }
        };

        var menu = await provider.GetMenuItemsFor(claims);

        menu.Any(item => item.UrlController == "Report").Should().Be(enabled);
        menu.Select(item => item.UrlView).Should().ContainInOrder("MenuSingleCheck", "MenuBulkCheck");
    }

    [Test]
    public async Task CachedLocalAuthorityMenu_IsUnavailableToOtherRolesAtTheSameOrganisation()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var provider = new MenuProvider(cache, Mock.Of<IFeatureManager>());
        var claims = new DfeClaims
        {
            Organisation = new Organisation { EstablishmentNumber = "894" },
            Roles = { new Role { Code = "mefcsLocalAuthority" } }
        };

        var localAuthorityMenu = await provider.GetMenuItemsFor(claims);
        localAuthorityMenu.Should().NotBeEmpty();

        claims.Roles[0].Code = "otherRole";
        var otherMenu = await provider.GetMenuItemsFor(claims);

        otherMenu.Should().BeEmpty();
    }
}
