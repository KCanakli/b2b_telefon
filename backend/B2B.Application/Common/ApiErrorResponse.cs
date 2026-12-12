namespace B2B.Application.Common;

public class ApiErrorResponse
{
    public string Code { get; init; } = "ERROR";
    public string Message { get; init; } = string.Empty;
    public string TraceId { get; init; } = string.Empty;
    public IDictionary<string, string[]>? Errors { get; init; }
}
