using System.Globalization;
using System.Text.Json.Serialization;

namespace AccountingWpf.Models;

public sealed class EmployeeRecord
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string FullName { get; set; } = string.Empty;
    public string EmployeeCode { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public string RoleDescription { get; set; } = string.Empty;
    public decimal BaseSalary { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [JsonIgnore]
    public string BaseSalaryDisplay => string.Format(new CultureInfo("fa-IR"), "{0:N0} تومان", BaseSalary);

    [JsonIgnore]
    public string DisplayName => $"{FullName} ({EmployeeCode})";
}
