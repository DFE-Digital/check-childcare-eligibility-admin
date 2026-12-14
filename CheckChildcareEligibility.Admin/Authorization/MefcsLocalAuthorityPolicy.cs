using CheckChildcareEligibility.Admin.Domain.DfeSignIn;

namespace CheckChildcareEligibility.Admin.Authorization;

public static class MefcsLocalAuthorityPolicy
{
    public const string Name = "MefcsLocalAuthority";

    private const string RequiredRoleCode = "mefcsLocalAuthority";

    internal static bool HasRequiredRole(IEnumerable<Role>? roles) =>
        roles?.Any(role => string.Equals(role.Code, RequiredRoleCode, StringComparison.OrdinalIgnoreCase)) == true;
}
