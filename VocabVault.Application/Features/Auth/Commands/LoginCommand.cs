using MediatR;
using VocabVault.Application.Features.Auth.Dtos;
using VocabVault.Domain.Common.Results;

namespace VocabVault.Application.Features.Auth.Commands;

public class LoginCommand : IRequest<Result<LoginDto>>
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
