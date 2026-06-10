namespace NestVisualEditor.Models;

public sealed record NestOperationResult(bool Success, string Message, string? Detail = null)
{
    public static NestOperationResult Ok(string message, string? detail = null) => new(true, message, detail);

    public static NestOperationResult Fail(string message, string? detail = null) => new(false, message, detail);
}
