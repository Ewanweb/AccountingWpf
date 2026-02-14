namespace AccountingWpf.Models;

public sealed class ChartAccount
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Level { get; set; } = string.Empty;
    public string ParentCode { get; set; } = string.Empty;
    public bool IsSystem { get; set; } = true;
}
