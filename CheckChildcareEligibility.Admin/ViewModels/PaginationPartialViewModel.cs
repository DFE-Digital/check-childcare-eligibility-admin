using CheckChildcareEligibility.Admin.Domain.Enums;

namespace CheckChildcareEligibility.Admin.ViewModels
{
    public class PaginationPartialViewModel
    {
        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
        public int RecordsPerPage { get; set; }
        public int TotalRecords { get; set; }
        public string ControllerName { get; set; }
        public string? Keyword { get; set; }
        public IEnumerable<BulkCheckStatus>? Status { get; set; }
        public string? DateFrom { get; set; }
        public FosterFamilyFilters FosterFamilyFilters { get; set; } = new();

    }
    public class FosterFamilyFilters
    {
       public string NinoFilter { get; set; } = string.Empty;
       public string ChildRecordStatusFilter { get; set; } = string.Empty;
    }
}
