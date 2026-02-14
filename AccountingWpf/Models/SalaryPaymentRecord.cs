using System.Globalization;
using System.Text.Json.Serialization;

namespace AccountingWpf.Models;

public sealed class SalaryPaymentRecord
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string EmployeeId { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
    public string Note { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [JsonIgnore]
    public string AmountDisplay => string.Format(new CultureInfo("fa-IR"), "{0:N0} تومان", Amount);

    [JsonIgnore]
    public string DateDisplay => Date.ToString("yyyy/MM/dd", new CultureInfo("fa-IR"));
}
