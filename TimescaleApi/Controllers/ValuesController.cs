using Microsoft.AspNetCore.Mvc;
using TimescaleApi.Models.Dtos;
using TimescaleApi.Services;

namespace TimescaleApi.Controllers;

[ApiController]
[Route("api/values")]
public class ValuesController : ControllerBase
{
    private readonly IQueryService _queryService;

    public ValuesController(IQueryService queryService)
    {
        _queryService = queryService;
    }

    /// <summary>
    /// Возвращает последние 10 значений по имени файла, отсортированные по Date (от новых к старым).
    /// </summary>
    [HttpGet("last")]
    [ProducesResponseType(typeof(IReadOnlyList<ValueDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<ValueDto>>> GetLast(
        [FromQuery] string fileName,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return BadRequest(new ErrorResponse
            {
                Message = "Не указано имя файла.",
                Errors = new[] { "Параметр fileName обязателен." }
            });
        }

        var values = await _queryService.GetLastValuesAsync(fileName, 10, cancellationToken);
        return Ok(values);
    }
}
