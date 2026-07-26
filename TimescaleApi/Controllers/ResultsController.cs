using Microsoft.AspNetCore.Mvc;
using TimescaleApi.Models.Dtos;
using TimescaleApi.Services;

namespace TimescaleApi.Controllers;

[ApiController]
[Route("api/results")]
public class ResultsController : ControllerBase
{
    private readonly IQueryService _queryService;

    public ResultsController(IQueryService queryService)
    {
        _queryService = queryService;
    }

    /// <summary>
    /// Возвращает список записей Results с опциональными фильтрами.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ResultDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ResultDto>>> Get(
        [FromQuery] ResultsFilter filter,
        CancellationToken cancellationToken)
    {
        var results = await _queryService.GetResultsAsync(filter, cancellationToken);
        return Ok(results);
    }
}
