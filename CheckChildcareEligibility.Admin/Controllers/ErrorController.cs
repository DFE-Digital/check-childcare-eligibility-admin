using CheckChildcareEligibility.Admin.Authorization;
using CheckChildcareEligibility.Admin.Models;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace CheckChildcareEligibility.Admin.Controllers;

public class ErrorController : Controller
{
    private readonly ILogger<ErrorController> _logger;

    public ErrorController(ILogger<ErrorController> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Index()
    {
        // Get the details of the exception that occurred
        var exceptionFeature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();

        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    public IActionResult Error404()
    {
        return View("NotFound");
    }

    public IActionResult Error500()
    {
        return View("ServiceProblem");
    }

    public IActionResult Error503()
    {
        return View("ServiceNotAvailable");
    }

    public IActionResult Error403()
    {
        var reason = HttpContext.Items[
            MefcsLocalAuthorityAuthorizationHandler.AuthorizationFailureReasonItem]?.ToString();

        return reason == MefcsLocalAuthorityAuthorizationHandler.UnauthorizedOrganization
            ? View("UnauthorizedOrganization")
            : View("UnauthorizedRole");
    }
}