namespace AgriConnect.Contracts.DTOs;

// Aggregated metrics, status breakdowns, and audit events shared with AdminService reports.
public class ActivityDto
{
    public DateTime At { get; set; }
    public string Area { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
}

public class MetricDto
{
    public string Label { get; set; } = string.Empty;
    public decimal Value { get; set; }
}

public class BreakdownDto
{
    public string Category { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class ReportDto
{
    public List<MetricDto> Metrics { get; set; } = new();
    public List<ActivityDto> Events { get; set; } = new();
    public List<BreakdownDto> Breakdowns { get; set; } = new();
}

public class IdResponseDto
{
    public int Id { get; set; }
}
