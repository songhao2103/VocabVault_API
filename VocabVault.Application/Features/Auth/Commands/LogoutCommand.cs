using MediatR;
using System.Text.Json.Serialization;
using VocabVault.Domain.Common.Results;

namespace VocabVault.Application.Features.Auth.Commands;

public class LogoutCommand : IRequest<Result<bool>>
{
    public string RefreshToken { get; set; } = string.Empty;

    [JsonIgnore] public string? IpAddress { get; set; }
}
