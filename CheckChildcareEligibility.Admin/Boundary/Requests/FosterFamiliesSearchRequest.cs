namespace CheckChildcareEligibility.Admin.Boundary.Requests
{
    public class FosterFamiliesSearchRequest
    {
        public int PageNumber { get; set; } = 1;

        public int PageSize { get; set; } = 10;

        public string NINOFilter { get; set; } = string.Empty;

        public string ChildRecordStatusFilter { get; set; } = string.Empty;

		public bool IgnorePagination { get; set; } = false;

		public FosterFamiliesSearchRequest(
			int pageNumber,
			int pageSize,
			string ninoFilter = "",
			string childRecordStatusFilter = "",
			bool ignorePagination = false)
		{
			PageNumber = pageNumber;
			PageSize = pageSize;
			NINOFilter = ninoFilter;
			ChildRecordStatusFilter = childRecordStatusFilter;
			IgnorePagination = ignorePagination;
		}
	}
}