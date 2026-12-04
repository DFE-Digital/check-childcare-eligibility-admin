using System.Text.Json.Serialization;
using CheckChildcareEligibility.Admin.Boundary.Responses;
using CheckChildcareEligibility.Admin.Domain.Constants;
using CheckChildcareEligibility.Admin.Domain.Enums.FosterFamilies;
using CheckChildcareEligibility.Admin.Helpers;
using CheckChildcareEligibility.Admin.Models;

namespace CheckChildcareEligibility.Admin.ViewModels;

public class FosterFamiliesCodeResponseViewModel
{
    public FosterChildResponse Response { get; set; }

    public UpdateCodeStatusAction Action => Response.Status switch
    {
        FosterChildRecordStatus.Active => UpdateCodeStatusAction.Archive,
        FosterChildRecordStatus.Archived => UpdateCodeStatusAction.Restore,
        _ => throw new InvalidOperationException($"Unsupported foster child status: {Response.Status}.")
    };

    public EligibilityCodeProperties CodeProperties { get; set; }

    [JsonIgnore]
    public string CodeStatus => WorkingFamiliesCheckHelper.GetCodeStatus_FF(CodeProperties);

    [JsonIgnore]
    public string[] ReconfirmStatus => WorkingFamiliesCheckHelper.GetReconfirmStatus(CodeProperties.ReconfirmationProperties);

    public string? Confirmation { get; set; }

}