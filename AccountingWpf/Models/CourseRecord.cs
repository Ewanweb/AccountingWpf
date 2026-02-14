using System.Globalization;
using System.Text.Json.Serialization;

namespace AccountingWpf.Models;

public sealed class CourseRecord
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = string.Empty;
    public string GroupName { get; set; } = string.Empty;
    public string InstructorName { get; set; } = string.Empty;
    public int Sessions { get; set; }
    public decimal TuitionFee { get; set; }
    public bool IsActive { get; set; } = true;

    [JsonIgnore]
    public string DisplayName => string.IsNullOrWhiteSpace(GroupName) ? Title : $"{Title} - {GroupName}";

    [JsonIgnore]
    public string TuitionDisplay => string.Format(new CultureInfo("fa-IR"), "{0:N0} تومان", TuitionFee);
}
