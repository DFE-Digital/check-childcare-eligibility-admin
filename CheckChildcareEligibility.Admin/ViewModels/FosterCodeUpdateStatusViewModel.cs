using CheckChildcareEligibility.Admin.Domain.Constants;
using CheckChildcareEligibility.Admin.Domain.Enums.FosterFamilies;

namespace CheckChildcareEligibility.Admin.ViewModels
{

    public class FosterCodeUpdateStatusViewModel
    {
        public Guid FosterChildId { get; set; }
        public UpdateCodeStatusAction Action { get; set; }

        public string UpdateToStatus { get; set; }
        public string Message { get; set; }
        public string ChildFirstName { get; set; }
        public string ChildLastName { get; set; }

        public FosterCodeUpdateStatusViewModel(){ }

        public FosterCodeUpdateStatusViewModel(Guid fosterChild, string childFirstName, string childLastName, UpdateCodeStatusAction action) {
            
            FosterChildId = fosterChild;
            ChildFirstName = childFirstName;
            ChildLastName = childLastName;
            Action = action;
            UpdateToStatus = action switch
            {
                UpdateCodeStatusAction.Archive => FosterFamiliesConstants.Status.Archived,
                UpdateCodeStatusAction.Restore => FosterFamiliesConstants.Status.Active,
                _ => throw new NotImplementedException()
            };
            Message = FosterFamiliesConstants.UpdateCodeStatusMessage[action];
        }
    }
}
