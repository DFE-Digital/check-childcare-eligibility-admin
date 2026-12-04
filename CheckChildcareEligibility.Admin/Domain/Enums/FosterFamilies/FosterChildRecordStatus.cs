using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace CheckChildcareEligibility.Admin.Domain.Enums.FosterFamilies;

[JsonConverter(typeof(StringEnumConverter))]
public enum FosterChildRecordStatus
{
    Active,
    Archived
}
