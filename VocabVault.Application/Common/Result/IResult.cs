namespace VocabVault.Application.Common.Result;

public interface IResult
{
    bool IsSuccess { get; }
    string Message { get; }
    int StatusCode { get; }
    List<string> Errors { get; }
}
