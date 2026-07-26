using TimescaleApi.Models.Entities;

namespace TimescaleApi.Services;

public interface IResultsAggregator
{
    Result Aggregate(string fileName, IReadOnlyList<ValueRecord> records);
}

public class ResultsAggregator : IResultsAggregator
{
    public Result Aggregate(string fileName, IReadOnlyList<ValueRecord> records)
    {
        if (records.Count == 0)
        {
            throw new ArgumentException("Нельзя агрегировать пустой набор записей.", nameof(records));
        }

        var minDate = records.Min(r => r.Date);
        var maxDate = records.Max(r => r.Date);
        var values = records.Select(r => r.Value).OrderBy(v => v).ToArray();

        return new Result
        {
            FileName = fileName,
            TimeDeltaSeconds = (maxDate - minDate).TotalSeconds,
            FirstOperationDate = minDate,
            AverageExecutionTime = records.Average(r => r.ExecutionTime),
            AverageValue = records.Average(r => r.Value),
            MedianValue = CalculateMedian(values),
            MaxValue = values[^1],
            MinValue = values[0]
        };
    }

    public static double CalculateMedian(IReadOnlyList<double> sortedValues)
    {
        var count = sortedValues.Count;
        if (count == 0)
        {
            throw new ArgumentException("Нельзя вычислить медиану для пустого набора.", nameof(sortedValues));
        }

        var mid = count / 2;
        if (count % 2 == 1)
        {
            return sortedValues[mid];
        }

        return (sortedValues[mid - 1] + sortedValues[mid]) / 2.0;
    }
}
