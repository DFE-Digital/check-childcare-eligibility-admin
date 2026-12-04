using CheckChildcareEligibility.Admin.Boundary.Responses;
using CheckChildcareEligibility.Admin.Domain.Enums.FosterFamilies;
using CheckChildcareEligibility.Admin.ViewModels;
using FluentAssertions;
using Newtonsoft.Json;

namespace CheckChildcareEligibility.Admin.Tests.ViewModels;

[TestFixture]
public class FosterFamiliesCodeResponseViewModelTests
{
    [Test]
    public void Action_WhenStatusIsOmittedFromApiResponse_DefaultsToArchive()
    {
        var response = JsonConvert.DeserializeObject<FosterChildResponse>("{}")!;

        response.Status.Should().Be(FosterChildRecordStatus.Active);
        new FosterFamiliesCodeResponseViewModel { Response = response }
            .Action.Should().Be(UpdateCodeStatusAction.Archive);
    }

    [Test]
    public void Action_WhenStatusIsArchived_ReturnsRestore()
    {
        var response = JsonConvert.DeserializeObject<FosterChildResponse>("{\"Status\":\"Archived\"}")!;

        new FosterFamiliesCodeResponseViewModel { Response = response }
            .Action.Should().Be(UpdateCodeStatusAction.Restore);
    }

    [Test]
    public void Action_WhenApiReturnsUnsupportedStatus_DeserializationFails()
    {
        FluentActions.Invoking(() => JsonConvert.DeserializeObject<FosterChildResponse>("{\"Status\":\"Deleted\"}"))
            .Should().Throw<JsonSerializationException>();
    }
}
