using CheckChildcareEligibility.Admin.Boundary.Responses;
using CheckChildcareEligibility.Admin.Controllers;
using CheckChildcareEligibility.Admin.Infrastructure;
using CheckChildcareEligibility.Admin.UseCases;
using CheckChildcareEligibility.Admin.ViewModels;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace CheckChildcareEligibility.Admin.Tests.Controllers;

public class WorkingFamiliesCheckControllerTests
{
    [Test]
    public async Task Loader_WhenCheckStatusIsError_ReturnsTechnicalErrorWithoutFetchingResult()
    {
        var session = Mock.Of<ISession>();
        var httpContext = new DefaultHttpContext { Session = session };
        var getStatus = new Mock<IGetCheckStatusUseCase>();
        getStatus.Setup(useCase => useCase.Execute("{}", session))
            .ReturnsAsync(new StatusValue { Status = "error" });
        var loadDetails = new Mock<ILoadParentAndChildDetailsUseCase>();
        loadDetails.Setup(useCase => useCase.Execute(null, null))
            .ReturnsAsync((new ParentAndChildViewModel(), new Dictionary<string, List<string>>()));
        var performCheck = new Mock<IPerformWFEligibilityCheckUseCase>(MockBehavior.Strict);
        using var controller = new WorkingFamiliesCheckController(
            NullLogger<WorkingFamiliesCheckController>.Instance,
            Mock.Of<ILoadParentDetailsUseCase>(),
            loadDetails.Object,
            performCheck.Object,
            getStatus.Object,
            Mock.Of<IValidateParentAndChildDetailsUseCase>(),
            Mock.Of<IDfeSignInApiService>(),
            new ConfigurationBuilder().Build())
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>()) { ["Response"] = "{}" }
        };

        var result = await controller.Loader_WF();

        result.Should().BeOfType<ViewResult>().Which.ViewName.Should().Be("Outcome/Technical_Error_WF");
        loadDetails.Verify(useCase => useCase.Execute(null, null), Times.Once);
        performCheck.VerifyNoOtherCalls();
    }
}
