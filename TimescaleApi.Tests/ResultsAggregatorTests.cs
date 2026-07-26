using TimescaleApi.Models.Entities;
using TimescaleApi.Services;

namespace TimescaleApi.Tests;

public class ResultsAggregatorTests
{
    private readonly ResultsAggregator _aggregator = new();

    [Fact]
    public void Aggregate_ComputesAllMetrics()
    {
        var records = new List<ValueRecord>
        {
            new() { FileName = "a.csv", Date = new DateTimeOffset(2024, 6, 1, 10, 0, 0, TimeSpan.Zero), ExecutionTime = 1, Value = 10 },
            new() { FileName = "a.csv", Date = new DateTimeOffset(2024, 6, 1, 10, 5, 0, TimeSpan.Zero), ExecutionTime = 3, Value = 20 },
            new() { FileName = "a.csv", Date = new DateTimeOffset(2024, 6, 1, 10, 10, 0, TimeSpan.Zero), ExecutionTime = 2, Value = 30 }
        };

        var result = _aggregator.Aggregate("a.csv", records);

        Assert.Equal("a.csv", result.FileName);
        Assert.Equal(600, result.TimeDeltaSeconds);
        Assert.Equal(records[0].Date, result.FirstOperationDate);
        Assert.Equal(2, result.AverageExecutionTime);
        Assert.Equal(20, result.AverageValue);
        Assert.Equal(20, result.MedianValue);
        Assert.Equal(30, result.MaxValue);
        Assert.Equal(10, result.MinValue);
    }

    [Theory]
    [InlineData(new double[] { 1 }, 1)]
    [InlineData(new double[] { 1, 3 }, 2)]
    [InlineData(new double[] { 1, 2, 3 }, 2)]
    [InlineData(new double[] { 1, 2, 3, 4 }, 2.5)]
    public void CalculateMedian_Works(double[] values, double expected)
    {
        var median = ResultsAggregator.CalculateMedian(values);
        Assert.Equal(expected, median);
    }
}
