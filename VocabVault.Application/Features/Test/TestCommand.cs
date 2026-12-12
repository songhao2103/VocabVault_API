using MediatR;
using VocabVault.Application.Common.Result;

namespace VocabVault.Application.Features.Test;

public class TestCommand : IRequest<Result<string>>
{
    public string Name { get; set; }
    public int Age { get; set; }
}
