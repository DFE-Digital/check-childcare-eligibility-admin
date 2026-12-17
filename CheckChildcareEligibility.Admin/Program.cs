using Azure.Extensions.AspNetCore.Configuration.Secrets;
using Azure.Identity;
using CheckChildcareEligibility.Admin;
using CheckChildcareEligibility.Admin.Gateways.Interfaces;
using CheckChildcareEligibility.Admin.Boundary.Requests;
using CheckChildcareEligibility.Admin.Domain.Validation;
using CheckChildcareEligibility.Admin.Infrastructure;
using CheckChildcareEligibility.Admin.Middleware;
using CheckChildcareEligibility.Admin.Usecases;
using CheckChildcareEligibility.Admin.UseCases;
using FluentValidation;
using System.Globalization;
using Microsoft.FeatureManagement;
using CheckChildcareEligibility.Admin.Services;

var builder = WebApplication.CreateBuilder(args);

CultureInfo.DefaultThreadCurrentCulture = new CultureInfo("en-GB");
CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("en-GB");

if (Environment.GetEnvironmentVariable("CHILDCARE_ADMIN_KEY_VAULT_NAME") != null)
{
    var keyVaultName = Environment.GetEnvironmentVariable("CHILDCARE_ADMIN_KEY_VAULT_NAME");
    var kvUri = $"https://{keyVaultName}.vault.azure.net";

    builder.Configuration.AddAzureKeyVault(
        new Uri(kvUri),
        new DefaultAzureCredential(),
        new AzureKeyVaultConfigurationOptions
        {
            ReloadInterval = TimeSpan.FromSeconds(60 * 10)
        }
    );
}

var hasApplicationInsightsConnectionString =
    !string.IsNullOrWhiteSpace(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]) ||
    !string.IsNullOrWhiteSpace(builder.Configuration["ApplicationInsights:ConnectionString"]);

if (!builder.Environment.IsDevelopment() || hasApplicationInsightsConnectionString)
{
    builder.Services.AddApplicationInsightsTelemetry();
}

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 104_857_600; // 100 MB
});
// Add services to the container.
builder.Services.AddServices(builder.Configuration);
builder.Services.AddSession(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});


builder.Services.AddScoped<ISessionContextService, SessionContextService>();

builder.Services.AddScoped<ILoadParentDetailsUseCase, LoadParentDetailsUseCase>();
builder.Services.AddScoped<ILoadParentAndChildDetailsUseCase, LoadParentAndChildDetailsUseCase>();
builder.Services.AddScoped<IPerformWFEligibilityCheckUseCase, PerformWFEligibilityCheckUseCase>();
builder.Services.AddScoped<IPerform2YoEligibilityCheckUseCase, Perform2YoEligibilityCheckUseCase>();
builder.Services.AddScoped<IPerformEyppEligibilityCheckUseCase, PerformEyppEligibilityCheckUseCase>();
builder.Services.AddScoped<IGetCheckStatusUseCase, GetCheckStatusUseCase>();
builder.Services.AddScoped<IGetBulkCheckStatusesUseCase, GetBulkCheckStatusesUseCase>();
builder.Services.AddScoped<IValidateParentDetailsUseCase, ValidateParentDetailsUseCase>();
builder.Services.AddScoped<IValidateParentAndChildDetailsUseCase, ValidateParentAndChildDetailsUseCase>();
builder.Services.AddScoped<IParseBulkCheckFileUseCase, ParseBulkCheckFileUseCase>();
builder.Services.AddScoped<IDeleteBulkCheckFileUseCase, DeleteBulkCheckFileUseCase>();
builder.Services.AddScoped<ISearchFosterFamiliesRecordsUseCase, SearchFosterFamiliesRecordsUseCase>();
builder.Services.AddScoped<ILoadFosterCarerDetailsUseCase, LoadFosterCarerDetailsUseCase>();
builder.Services.AddScoped<IValidateFosterCarerDetailsUseCase, ValidateFosterCarerDetailsUseCase>();
builder.Services.AddScoped<ILoadFosterPartnerDetailsUseCase, LoadFosterPartnerDetailsUseCase>();
builder.Services.AddScoped<IValidateFosterPartnerDetailsUseCase, ValidateFosterPartnerDetailsUseCase>();
builder.Services.AddScoped<ILoadFosterChildDetailsUseCase, LoadFosterChildDetailsUseCase>();
builder.Services.AddScoped<IValidateFosterChildDetailsUseCase, ValidateFosterChildDetailsUseCase>();
builder.Services.AddScoped<IValidateFosterApplicationSubmittedDateUseCase, ValidateFosterApplicationSubmittedDateUseCase>();
builder.Services.AddScoped<ICreateFosterFamilyUseCase, CreateFosterFamilyUseCase>();
builder.Services.AddScoped<ICreateFosterChildUseCase, CreateFosterChildUseCase>();
builder.Services.AddScoped<IGetFosterFamilyUseCase, GetFosterFamilyUseCase>();
builder.Services.AddScoped<IGetFosterChildUseCase, GetFosterChildUseCase>();
builder.Services.AddScoped<IUpdateFosterCarerUseCase, UpdateFosterCarerUseCase>();
builder.Services.AddScoped<IValidator<IEligibilityServiceType>, CheckEligibilityRequestDataValidator>();
builder.Services.AddScoped<IPerformEligibilityCodeHistoryReportUseCase, PerformEligibilityCodeHistoryReportUseCase>();
builder.Services.AddScoped<IValidateEligibilityCodeUseCase, ValidateEligibilityCodeUseCase>();
builder.Services.AddScoped<IPreviewFosterFamilyCodeUseCase, PreviewFosterFamilyCodeUseCase>();
builder.Services.AddScoped<IValidateFosterCodeReconfirmDateUseCase, ValidateFosterCodeReconfirmDateUseCase>();
builder.Services.AddScoped<IPreviewFosterCodeReconfirmUseCase, PreviewFosterCodeReconfirmUseCase>();
builder.Services.AddScoped<IReconfirmFosterCodeUseCase, ReconfirmFosterCodeUseCase>();
builder.Services.AddScoped<IUpdateFosterChildUseCase, UpdateFosterChildUseCase>();
builder.Services.AddSession();

var dfeSignInConfiguration = new DfeSignInConfiguration();
builder.Configuration.GetSection("DfeSignIn").Bind(dfeSignInConfiguration);
builder.Services.AddDfeSignInAuthentication(dfeSignInConfiguration);

//builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
//builder.Services.AddProblemDetails();

builder.Services.AddHealthChecks();

builder.Services.AddSingleton<IMenuProvider, MenuProvider>();

builder.Services.AddFeatureManagement();

var app = builder.Build();

// Configure the HTTP request pipeline.
var useCustomErrorPages = app.Configuration.GetValue<bool>("UseCustomErrorPages");

if (!app.Environment.IsDevelopment() || useCustomErrorPages)
{
    app.UseMiddleware<CustomExceptionHandlerMiddleware>();
    app.UseStatusCodePagesWithReExecute("/Error/Error{0}");
}

app.MapHealthChecks("/healthcheck");

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseAuthorization();
app.Use((context, next) =>
{
    context.Response.Headers["strict-transport-security"] = "max-age=31536000; includeSubDomains";
    context.Response.Headers["Content-Security-Policy"] = "default-src 'self' https://*.clarity.ms https://c.bing.com";
    context.Response.Headers["X-Frame-Options"] = "sameorigin";
    context.Response.Headers["Cache-Control"] = "Private";
    context.Response.Headers["X-XSS-Protection"] = "1; mode=block";
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    if (!builder.Configuration.GetValue<bool>("AllowSearchIndexing"))
    {
        context.Response.Headers["X-Robots-Tag"] = "noindex,nofollow";
    }
    return next.Invoke();
});
app.UseSession();
app.MapControllerRoute(
    "default",
    "{controller=Start}/{action=Index}/{id?}");
app.Run();