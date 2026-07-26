namespace TimescaleApi.Models.Dtos;

public class ErrorResponse
{
    public string Message { get; set; } = string.Empty;
    public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();
}
