using CheckChildcareEligibility.Admin.Domain.DfeSignIn;
using CheckChildcareEligibility.Admin.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using System.Text.Json;

namespace CheckChildcareEligibility.Admin.Authorization;

public sealed class MefcsLocalAuthorityAuthorizationHandler
    : AuthorizationHandler<MefcsLocalAuthorityRequirement>
{
    public const string AuthorizationFailureReasonItem = "MefcsLocalAuthority.AuthorizationFailureReason";
    public const string DfeClaimsItem = "MefcsLocalAuthority.DfeClaims";
    public const string UnauthorizedOrganization = "UnauthorizedOrganization";
    public const string UnauthorizedRole = "UnauthorizedRole";

    private const string RequiredRoleCode = "mefcsLocalAuthority";
    private readonly IDfeSignInApiService _dfeSignInApiService;

    public MefcsLocalAuthorityAuthorizationHandler(IDfeSignInApiService dfeSignInApiService)
    {
        _dfeSignInApiService = dfeSignInApiService;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        MefcsLocalAuthorityRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            return;
        }

        DfeClaims? claims;
        // Attempt to retrieve DfE claims from the user's claims
        try
        {
            claims = DfeSignInExtensions.GetDfeClaims(context.User.Claims);
        }
        catch (JsonException)
        {
            context.Fail();
            if (context.Resource is HttpContext httpContext)
            {
                httpContext.Items[AuthorizationFailureReasonItem] = UnauthorizedOrganization;
            }
            return;
        }
        catch (InvalidOperationException)
        {
            context.Fail();
            if (context.Resource is HttpContext httpContext)
            {
                httpContext.Items[AuthorizationFailureReasonItem] = UnauthorizedOrganization;
            }
            return;
        }
         // if organisation category is not "Local Authority", fail authorization
        if (claims?.Organisation?.Category?.Name == null ||
            !claims.Organisation.Category.Name.Equals("Local Authority", StringComparison.OrdinalIgnoreCase))
        {
            context.Fail();
            if (context.Resource is HttpContext httpContext)
            {
                httpContext.Items[AuthorizationFailureReasonItem] = UnauthorizedOrganization;
            }
            return;
        }
        // Fetch dfe sign-in roles for user
        if (claims.Organisation.Id != Guid.Empty && !string.IsNullOrEmpty(claims.User?.Id))
        {
            claims.Roles = await _dfeSignInApiService.GetUserRolesAsync(
                claims.User.Id,
                claims.Organisation.Id);
        }
       // Store the DfE claims in the HttpContext.Items for later use
        if (context.Resource is HttpContext httpContextWithClaims)
        {
            httpContextWithClaims.Items[DfeClaimsItem] = claims;
        }

        var hasRequiredRole = claims.Roles?.Any(role =>
            role.Code?.Equals(RequiredRoleCode, StringComparison.OrdinalIgnoreCase) == true) == true;

        if (!hasRequiredRole)
        {
            context.Fail();
            if (context.Resource is HttpContext httpContext)
            {
                httpContext.Items[AuthorizationFailureReasonItem] = UnauthorizedRole;
            }
            return;
        }

        context.Succeed(requirement);
    }
}
