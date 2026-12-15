namespace VocabVault.Api.Models;

public sealed record ApiResponse<T>(
    bool Success,
    T? Data,
    ApiErrorResponse? Error,
    int StatusCode);

public sealed record ApiErrorResponse(
    string Code,
    string Message,
    IReadOnlyDictionary<string, string[]>? Details = null);
