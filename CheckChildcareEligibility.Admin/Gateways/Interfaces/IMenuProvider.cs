using CheckChildcareEligibility.Admin.Authorization;
using CheckChildcareEligibility.Admin.Domain.Constants;
using CheckChildcareEligibility.Admin.Domain.DfeSignIn;
using CheckChildcareEligibility.Admin.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.FeatureManagement;

namespace CheckChildcareEligibility.Admin.Gateways.Interfaces;

public interface IMenuProvider
{
    Task<IEnumerable<MenuItem>> GetMenuItemsFor(DfeClaims claims);
    IEnumerable<MenuItem> GetMenuItemsForReports();
}

public class MenuProvider : IMenuProvider
{
    private const string LocalAuthorityMenuCacheKey = "ChildcareAdmin.LocalAuthorityMenu";

    private readonly IMemoryCache _cache;
    private readonly IFeatureManager _featureManager;

    public MenuProvider(IMemoryCache cache, IFeatureManager featureManager)
    {
        _cache = cache;
        _featureManager = featureManager;
    }

    public async Task<IEnumerable<MenuItem>> GetMenuItemsFor(DfeClaims claims)
    {
        if (!MefcsLocalAuthorityPolicy.HasRequiredRole(claims?.Roles))
        {
            return Array.Empty<MenuItem>();
        }

        var cacheHit = _cache.TryGetValue(LocalAuthorityMenuCacheKey, out List<MenuItem>? cachedMenu);
        if (cacheHit && cachedMenu is not null)
        {
            return cachedMenu;
        }
        var menu = await FilterTilesAsync(BuildLocalAuthorityMenu());
        _cache.Set(LocalAuthorityMenuCacheKey, menu, TimeSpan.FromMinutes(5));
        return menu;
    }

    private async Task<List<MenuItem>> FilterTilesAsync(IEnumerable<MenuItem> items)
    {
        var result = new List<MenuItem>();

        foreach (var item in items)
        {
            if (!string.IsNullOrEmpty(item.FeatureName))
            {
                if (!await _featureManager.IsEnabledAsync(item.FeatureName))
                    continue; // hide tile
            }

            result.Add(item);
        }

        return result;
    }

    private static IEnumerable<MenuItem> BuildLocalAuthorityMenu()
    {
        return new[]
        {
            new MenuItem(
                "Home",
                "Home",
                "Dashboard",
                "Home",
                ""
            ),
            new MenuItem(
                "Run a check",
                "Run a check",
                "Run an eligibility check for one parent or guardian.",
                "Home",
                "MenuSingleCheck"
            ),
            new MenuItem(
                "Run batch check",
                "Run a batch check",
                "Run an eligibility check for multiple parents or guardians.",
                "Home",
                "MenuBulkCheck"
            ),
            new MenuItem(
                "Manage foster families",
                "Manage foster families",
                "Manage foster families claiming Childcare for working families.",
                "FosterFamilies",
                "Search",
                featureName: Features.FosterFamilies
            ),
            new MenuItem(
                "Run reports",
                "Run reports",
                "Run and export reports on all applications for childcare.",
                "Report",
                "Reports",
                featureName: Features.Reports
            ),
            new MenuItem(
                "Guidance",
                "Guidance",
                "Read guidance on running eligibility checks and managing foster families.",
                "Home",
                "GuidanceHome"
            )
        };
    }

    public IEnumerable<MenuItem> GetMenuItemsForReports()
    {
        return BuildMenuForRoleReports();
    }
    private IEnumerable<MenuItem> BuildMenuForRoleReports()
    {
        return new[] {
            new MenuItem(
            "View eligibility code history",
            "View eligibility code history",
            "View the event listing for a code, showing application and reconfirmation history",
            "Report",
            "Code_Search"
            )
        };
    }
}