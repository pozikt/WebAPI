using System.Text;
using TimescaleApi.Services;

namespace TimescaleApi.Tests;

public class CsvParserTests
{
    private readonly CsvParser _parser = new();

    [Fact]
    public void Parse_ValidFile_ReturnsRecords()
    {
        var csv = """
            Date;ExecutionTime;Value
            2024-06-01T10-00-00.0000Z;1.5;10.0
            2024-06-01T10-05-00.0000Z;2.0;20.5
            """;

        var result = _parser.Parse(ToStream(csv), "sample.csv");

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
        Assert.Equal(2, result.Records.Count);
        Assert.Equal(1.5, result.Records[0].ExecutionTime);
        Assert.Equal(20.5, result.Records[1].Value);
    }

    [Fact]
    public void Parse_NegativeValue_IsInvalid()
    {
        var csv = """
            Date;ExecutionTime;Value
            2024-06-01T10-00-00.0000Z;1.5;-1
            """;

        var result = _parser.Parse(ToStream(csv), "bad.csv");

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("Value не может быть меньше 0"));
    }

    [Fact]
    public void Parse_NegativeExecutionTime_IsInvalid()
    {
        var csv = """
            Date;ExecutionTime;Value
            2024-06-01T10-00-00.0000Z;-0.1;10
            """;

        var result = _parser.Parse(ToStream(csv), "bad.csv");

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("ExecutionTime не может быть меньше 0"));
    }

    [Fact]
    public void Parse_DateBefore2000_IsInvalid()
    {
        var csv = """
            Date;ExecutionTime;Value
            1999-12-31T23-59-59.0000Z;1;1
            """;

        var result = _parser.Parse(ToStream(csv), "bad.csv");

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("раньше 01.01.2000"));
    }

    [Fact]
    public void Parse_MissingField_IsInvalid()
    {
        var csv = """
            Date;ExecutionTime;Value
            2024-06-01T10-00-00.0000Z;1.5;
            """;

        var result = _parser.Parse(ToStream(csv), "bad.csv");

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("отсутствие одного из значений"));
    }

    [Fact]
    public void Parse_EmptyData_IsInvalid()
    {
        var csv = """
            Date;ExecutionTime;Value
            """;

        var result = _parser.Parse(ToStream(csv), "empty.csv");

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("меньше 1"));
    }

    [Fact]
    public void Parse_WrongTypes_IsInvalid()
    {
        var csv = """
            Date;ExecutionTime;Value
            not-a-date;abc;xyz
            """;

        var result = _parser.Parse(ToStream(csv), "bad.csv");

        Assert.False(result.IsValid);
        Assert.NotEmpty(result.Errors);
    }

    private static MemoryStream ToStream(string content) =>
        new(Encoding.UTF8.GetBytes(content));
}
