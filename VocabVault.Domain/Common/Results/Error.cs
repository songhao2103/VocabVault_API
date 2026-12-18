namespace VocabVault.Domain.Common.Results;

public enum ErrorType { Failure, Validation, NotFound, Conflict, Unauthorized, Forbidden, TooManyRequests, ServiceUnavailable }

public record Error(string Code, string Message, ErrorType Type = ErrorType.Failure);
