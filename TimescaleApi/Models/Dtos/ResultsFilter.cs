namespace TimescaleApi.Models.Dtos;

public class ResultsFilter
{
    public string? FileName { get; set; }
    public DateTimeOffset? FirstOperationFrom { get; set; }
    public DateTimeOffset? FirstOperationTo { get; set; }
    public double? AverageValueFrom { get; set; }
    public double? AverageValueTo { get; set; }
    public double? AverageExecutionTimeFrom { get; set; }
    public double? AverageExecutionTimeTo { get; set; }
}
