using Microsoft.AspNetCore.Mvc;
using TimescaleApi.Models.Dtos;
using TimescaleApi.Services;

namespace TimescaleApi.Controllers;

[ApiController]
[Route("api/files")]
public class FilesController : ControllerBase
{
    private readonly ICsvProcessingService _csvProcessingService;

    public FilesController(ICsvProcessingService csvProcessingService)
    {
        _csvProcessingService = csvProcessingService;
    }

    /// <summary>
    /// Загружает CSV-файл, валидирует данные, сохраняет Values и агрегирует Results.
    /// При повторной загрузке файла с тем же именем данные перезаписываются.
    /// </summary>
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upload(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new ErrorResponse
            {
                Message = "Файл не передан или пуст.",
                Errors = new[] { "Необходимо передать CSV-файл." }
            });
        }

        var fileName = Path.GetFileName(file.FileName);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return BadRequest(new ErrorResponse
            {
                Message = "Некорректное имя файла.",
                Errors = new[] { "Имя файла обязательно." }
            });
        }

        await using var stream = file.OpenReadStream();
        var (success, errors) = await _csvProcessingService.ProcessAsync(stream, fileName, cancellationToken);

        if (!success)
        {
            return BadRequest(new ErrorResponse
            {
                Message = "CSV-файл невалиден. Изменения не сохранены.",
                Errors = errors
            });
        }

        return Ok(new { Message = "Файл успешно обработан.", FileName = fileName });
    }
}
