using CheckChildcareEligibility.Admin.Authorization;
using CheckChildcareEligibility.Admin.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;

namespace CheckChildcareEligibility.Admin.Tests.Controllers;

[TestFixture]
internal class ErrorControllerTests
{
    private ErrorController _sut = null!;
    private DefaultHttpContext _httpContext = null!;
    private ILogger<ErrorController> _loggerMock;

    [SetUp]
    public void SetUp()
    {
        _httpContext = new DefaultHttpContext();
        _loggerMock = Mock.Of<ILogger<ErrorController>>();
        _sut = new ErrorController(_loggerMock)
        {
            ControllerContext = new ControllerContext { HttpContext = _httpContext }
        };
    }

    [TearDown]
    public void TearDown()
    {
        _sut.Dispose();
    }

    [Test]
    public void Error404_ReturnsNotFoundView()
    {
        var result = _sut.Error404().Should().BeOfType<ViewResult>().Subject;

        result.ViewName.Should().Be("NotFound");
    }

    [Test]
    public void Error500_ReturnsServiceProblemView()
    {
        var result = _sut.Error500().Should().BeOfType<ViewResult>().Subject;

        result.ViewName.Should().Be("ServiceProblem");
    }

    [Test]
    public void Error503_ReturnsServiceNotAvailableView()
    {
        var result = _sut.Error503().Should().BeOfType<ViewResult>().Subject;

        result.ViewName.Should().Be("ServiceNotAvailable");
    }

    [Test]
    public void Error403_WhenOrganizationIsUnauthorized_ReturnsUnauthorizedOrganizationView()
    {
        _httpContext.Items[MefcsLocalAuthorityAuthorizationHandler.AuthorizationFailureReasonItem] =
            MefcsLocalAuthorityAuthorizationHandler.UnauthorizedOrganization;

        var result = _sut.Error403().Should().BeOfType<ViewResult>().Subject;

        result.ViewName.Should().Be("UnauthorizedOrganization");
    }

    [Test]
    public void Error403_WhenRoleIsUnauthorized_ReturnsUnauthorizedRoleView()
    {
        _httpContext.Items[MefcsLocalAuthorityAuthorizationHandler.AuthorizationFailureReasonItem] =
            MefcsLocalAuthorityAuthorizationHandler.UnauthorizedRole;

        var result = _sut.Error403().Should().BeOfType<ViewResult>().Subject;

        result.ViewName.Should().Be("UnauthorizedRole");
    }
}
