namespace VocabVault.Domain.Common.Results;

// ValidationError.cs
public sealed record ValidationError(Dictionary<string, string[]> Errors)
    : Error("Validation.Failed", "Dữ liệu không hợp lệ", ErrorType.Validation);
