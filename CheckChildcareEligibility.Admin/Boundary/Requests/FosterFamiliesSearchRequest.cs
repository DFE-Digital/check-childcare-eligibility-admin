using CheckChildcareEligibility.Admin.Domain.Enums.FosterFamilies;

namespace CheckChildcareEligibility.Admin.Boundary.Requests
{
    public class FosterFamiliesSearchRequest
    {
        public int PageNumber { get; set; } = 1;

        public int PageSize { get; set; } = 10;

        public string NINOFilter { get; set; } = string.Empty;
        public FosterChildRecordStatus ChildRecordStatusFilter { get; } = FosterChildRecordStatus.Active;

        public FosterFamiliesSearchRequest(
            int pageNumber,
            int pageSize,
            string ninoFilter = "",
            FosterChildRecordStatus childRecordStatusFilter = FosterChildRecordStatus.Active)
        {
            if (!Enum.IsDefined(childRecordStatusFilter))
            {
                throw new ArgumentOutOfRangeException(nameof(childRecordStatusFilter), childRecordStatusFilter, "Unsupported foster child status.");
            }

            PageNumber = pageNumber;
            PageSize = pageSize;
            NINOFilter = ninoFilter;
            ChildRecordStatusFilter = childRecordStatusFilter;
        }
    }
}
