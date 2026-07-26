using Microsoft.EntityFrameworkCore;
using TimescaleApi.Data;
using TimescaleApi.Models.Dtos;

namespace TimescaleApi.Services;

public interface IQueryService
{
    Task<IReadOnlyList<ResultDto>> GetResultsAsync(ResultsFilter filter, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ValueDto>> GetLastValuesAsync(string fileName, int count = 10, CancellationToken cancellationToken = default);
}

public class QueryService : IQueryService
{
    private readonly AppDbContext _dbContext;

    public QueryService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ResultDto>> GetResultsAsync(
        ResultsFilter filter,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Results.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.FileName))
        {
            query = query.Where(r => r.FileName == filter.FileName);
        }

        if (filter.FirstOperationFrom.HasValue)
        {
            query = query.Where(r => r.FirstOperationDate >= filter.FirstOperationFrom.Value);
        }

        if (filter.FirstOperationTo.HasValue)
        {
            query = query.Where(r => r.FirstOperationDate <= filter.FirstOperationTo.Value);
        }

        if (filter.AverageValueFrom.HasValue)
        {
            query = query.Where(r => r.AverageValue >= filter.AverageValueFrom.Value);
        }

        if (filter.AverageValueTo.HasValue)
        {
            query = query.Where(r => r.AverageValue <= filter.AverageValueTo.Value);
        }

        if (filter.AverageExecutionTimeFrom.HasValue)
        {
            query = query.Where(r => r.AverageExecutionTime >= filter.AverageExecutionTimeFrom.Value);
        }

        if (filter.AverageExecutionTimeTo.HasValue)
        {
            query = query.Where(r => r.AverageExecutionTime <= filter.AverageExecutionTimeTo.Value);
        }

        return await query
            .OrderBy(r => r.FileName)
            .Select(r => new ResultDto
            {
                FileName = r.FileName,
                TimeDeltaSeconds = r.TimeDeltaSeconds,
                FirstOperationDate = r.FirstOperationDate,
                AverageExecutionTime = r.AverageExecutionTime,
                AverageValue = r.AverageValue,
                MedianValue = r.MedianValue,
                MaxValue = r.MaxValue,
                MinValue = r.MinValue
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ValueDto>> GetLastValuesAsync(
        string fileName,
        int count = 10,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Values
            .AsNoTracking()
            .Where(v => v.FileName == fileName)
            .OrderByDescending(v => v.Date)
            .Take(count)
            .Select(v => new ValueDto
            {
                Date = v.Date,
                ExecutionTime = v.ExecutionTime,
                Value = v.Value
            })
            .ToListAsync(cancellationToken);
    }
}
