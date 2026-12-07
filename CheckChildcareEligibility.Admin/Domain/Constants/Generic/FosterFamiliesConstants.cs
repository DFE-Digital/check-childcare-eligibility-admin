using CheckChildcareEligibility.Admin.Domain.Enums.FosterFamilies;

namespace CheckChildcareEligibility.Admin.Domain.Constants;

public static class FosterFamiliesConstants
{

    public const string CodeChildTooYoung = "Child is too young";
    public const string CodeNotValidYet = "Cannot be used yet";
    public const string CodeInGracePeriod = "In grace period";
    public const string CodeExpired = "Expired";
    public const string CodeValidFor = "Valid for";

    public const int SubmissionDateWindowDays = 31;

    public static class Status
    {
        public const string Active = "Active";
        public const string Archived = "Archived";
    }

    public static readonly Dictionary<UpdateCodeStatusAction, string> UpdateCodeStatusMessage = new()
    {
        { UpdateCodeStatusAction.Restore, "You will be able to reconfirm this code and edit child, carer, and partner details when the code is restored."},
        { UpdateCodeStatusAction.Archive, "You can view and restore archived codes." }
    };
        
        
     
}