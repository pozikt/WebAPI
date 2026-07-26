using Microsoft.EntityFrameworkCore;
using TimescaleApi.Data;
using TimescaleApi.Models.Dtos;
using TimescaleApi.Models.Entities;

namespace TimescaleApi.Services;

public interface ICsvProcessingService
{
    Task<(bool Success, IReadOnlyList<string> Errors)> ProcessAsync(
        Stream stream,
        string fileName,
        CancellationToken cancellationToken = default);
}

public class CsvProcessingService : ICsvProcessingService
{
    private readonly AppDbContext _dbContext;
    private readonly ICsvParser _csvParser;
    private readonly IResultsAggregator _resultsAggregator;

    public CsvProcessingService(
        AppDbContext dbContext,
        ICsvParser csvParser,
        IResultsAggregator resultsAggregator)
    {
        _dbContext = dbContext;
        _csvParser = csvParser;
        _resultsAggregator = resultsAggregator;
    }

    public async Task<(bool Success, IReadOnlyList<string> Errors)> ProcessAsync(
        Stream stream,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        var parseResult = _csvParser.Parse(stream, fileName);
        if (!parseResult.IsValid)
        {
            return (false, parseResult.Errors);
        }

        var useTransaction = _dbContext.Database.IsRelational();
        await using var transaction = useTransaction
            ? await _dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;

        try
        {
            var existingValues = _dbContext.Values.Where(v => v.FileName == fileName);
            _dbContext.Values.RemoveRange(existingValues);

            var existingResults = _dbContext.Results.Where(r => r.FileName == fileName);
            _dbContext.Results.RemoveRange(existingResults);

            await _dbContext.SaveChangesAsync(cancellationToken);

            await _dbContext.Values.AddRangeAsync(parseResult.Records, cancellationToken);

            var result = _resultsAggregator.Aggregate(fileName, parseResult.Records);
            await _dbContext.Results.AddAsync(result, cancellationToken);

            await _dbContext.SaveChangesAsync(cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return (true, Array.Empty<string>());
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync(cancellationToken);
            }

            throw;
        }
    }
}
