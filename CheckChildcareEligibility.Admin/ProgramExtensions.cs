using CheckChildcareEligibility.Admin.Gateways;
using CheckChildcareEligibility.Admin.Gateways.Interfaces;
using CheckChildcareEligibility.Admin.Authorization;
using Microsoft.AspNetCore.Authorization;

namespace CheckChildcareEligibility.Admin;

public static class ProgramExtensions
{
    public static IServiceCollection AddServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllersWithViews();

        services.AddAuthorization(options =>
        {
            options.AddPolicy(MefcsLocalAuthorityPolicy.Name, policy =>
            {
                policy.RequireAuthenticatedUser();
                policy.AddRequirements(new MefcsLocalAuthorityRequirement());
            });
        });
        services.AddScoped<IAuthorizationHandler, MefcsLocalAuthorityAuthorizationHandler>();

        services.AddHttpContextAccessor();
        services.AddHttpClient<ICheckGateway, CheckGateway>(client =>
        {
            client.BaseAddress = new Uri(configuration["Api:Host"]);
        });
        services.AddHttpClient<IReportGateway, ReportGateway>(client =>
        {
            client.BaseAddress = new Uri(configuration["Api:Host"]);
        });
        services.AddHttpClient<IFosterFamiliesGateway, FosterFamiliesGateway>(client =>
        {
            client.BaseAddress = new Uri(configuration["Api:Host"]);
        });

        return services;
    }
}