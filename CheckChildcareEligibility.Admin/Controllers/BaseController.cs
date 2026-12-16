using CheckChildcareEligibility.Admin.Domain.DfeSignIn;
using CheckChildcareEligibility.Admin.Authorization;
using CheckChildcareEligibility.Admin.Helpers;
using CheckChildcareEligibility.Admin.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Text.Json;

namespace CheckChildcareEligibility.Admin.Controllers;

[Authorize(Policy = MefcsLocalAuthorityPolicy.Name)]
public class BaseController : Controller
{
    protected DfeClaims? _Claims;

    private readonly IDfeSignInApiService _dfeSignInApiService;
    private readonly IConfiguration _config;

    public BaseController(
        IDfeSignInApiService dfeSignInApiService,
        IConfiguration configuration)
    {
        _dfeSignInApiService = dfeSignInApiService;
        _config = configuration;
    }

    public async Task GetDfeClaimsAsync()
    {
        var httpContext = ControllerContext?.HttpContext;
        if (httpContext == null)
        {
            return;
        }

        var items = httpContext.Items;
        if (items != null &&
            items.TryGetValue(MefcsLocalAuthorityAuthorizationHandler.DfeClaimsItem, out var cachedClaims) &&
            cachedClaims is DfeClaims dfeClaims)
        {
            _Claims = dfeClaims;
            return;
        }

        try
        {
            _Claims = httpContext.User == null ? null : DfeSignInExtensions.GetDfeClaims(httpContext.User.Claims);
        }
        catch (JsonException)
        {
            _Claims = null;
        }
        catch (InvalidOperationException)
        {
            _Claims = null;
        }
        catch (NullReferenceException)
        {
            _Claims = null;
        }

        // Fetch roles from DfE Sign-in API
        if (_Claims?.Organisation?.Id != null && _Claims.Organisation.Id != Guid.Empty && !string.IsNullOrEmpty(_Claims.User?.Id))
        {
            _Claims.Roles = await _dfeSignInApiService.GetUserRolesAsync(_Claims.User.Id, _Claims.Organisation.Id);
        }
    }

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        await GetDfeClaimsAsync();
        ViewBag.Claims = _Claims;
        await base.OnActionExecutionAsync(context, next);
    }

    internal int GetLocalAuthorityId()
    {
        return int.Parse(_Claims.Organisation.EstablishmentNumber);
    }

     public bool IsWorkingFamiliesEnabledForLA()
    {
        var localAuthorityId = _Claims.Organisation.EstablishmentNumber?.Trim();
        
        var betaList = _config.GetValue<string> ("FeatureFlags:LAsThatCanUseWF");
     
         return OrganisationRolesHelper.IsWorkingFamiliesEnabledForLA(betaList, localAuthorityId);
    }
}