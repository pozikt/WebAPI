using Microsoft.EntityFrameworkCore;
using System.Text;
using TimescaleApi.Data;
using TimescaleApi.Services;

namespace TimescaleApi.Tests;

public class CsvProcessingServiceTests
{
    [Fact]
    public async Task ProcessAsync_ValidFile_SavesValuesAndResult()
    {
        await using var db = CreateDbContext();
        var service = new CsvProcessingService(db, new CsvParser(), new ResultsAggregator());

        var csv = """
            Date;ExecutionTime;Value
            2024-06-01T10-00-00.0000Z;1.5;10.0
            2024-06-01T10-10-00.0000Z;2.5;30.0
            """;

        var (success, errors) = await service.ProcessAsync(ToStream(csv), "sample.csv");

        Assert.True(success);
        Assert.Empty(errors);
        Assert.Equal(2, await db.Values.CountAsync());
        Assert.Equal(1, await db.Results.CountAsync());

        var result = await db.Results.SingleAsync();
        Assert.Equal(600, result.TimeDeltaSeconds);
        Assert.Equal(20, result.AverageValue);
        Assert.Equal(2, result.AverageExecutionTime);
    }

    [Fact]
    public async Task ProcessAsync_SameFileName_Overwrites()
    {
        await using var db = CreateDbContext();
        var service = new CsvProcessingService(db, new CsvParser(), new ResultsAggregator());

        var first = """
            Date;ExecutionTime;Value
            2024-06-01T10-00-00.0000Z;1;10
            """;
        var second = """
            Date;ExecutionTime;Value
            2024-07-01T10-00-00.0000Z;2;20
            2024-07-01T11-00-00.0000Z;4;40
            """;

        await service.ProcessAsync(ToStream(first), "sample.csv");
        await service.ProcessAsync(ToStream(second), "sample.csv");

        Assert.Equal(2, await db.Values.CountAsync());
        Assert.Equal(1, await db.Results.CountAsync());
        Assert.Equal(30, (await db.Results.SingleAsync()).AverageValue);
    }

    [Fact]
    public async Task ProcessAsync_InvalidFile_DoesNotSave()
    {
        await using var db = CreateDbContext();
        var service = new CsvProcessingService(db, new CsvParser(), new ResultsAggregator());

        var csv = """
            Date;ExecutionTime;Value
            2024-06-01T10-00-00.0000Z;-1;10
            """;

        var (success, errors) = await service.ProcessAsync(ToStream(csv), "bad.csv");

        Assert.False(success);
        Assert.NotEmpty(errors);
        Assert.Equal(0, await db.Values.CountAsync());
        Assert.Equal(0, await db.Results.CountAsync());
    }

    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private static MemoryStream ToStream(string content) =>
        new(Encoding.UTF8.GetBytes(content));
}
