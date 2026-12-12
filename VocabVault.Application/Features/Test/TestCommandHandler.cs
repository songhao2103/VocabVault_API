using MediatR;
using VocabVault.Application.Common.Result;

namespace VocabVault.Application.Features.Test;

internal class TestCommandHandler : IRequestHandler<TestCommand, Result<string>>
{
    public Task<Result<string>> Handle(TestCommand request, CancellationToken cancellationToken)
    {
        return Task.FromResult(Result<string>.Success($"Hello {request.Name}, you are {request.Age} years old!", 200));
    }
}
