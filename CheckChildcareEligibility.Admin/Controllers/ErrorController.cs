using CheckChildcareEligibility.Admin.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CheckChildcareEligibility.Admin.Controllers;

public class ErrorController : Controller
{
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