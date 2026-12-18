using MediatR;
using System.Text.Json.Serialization;
using VocabVault.Application.Features.Auth.Dtos;
using VocabVault.Domain.Common.Results;

namespace VocabVault.Application.Features.Auth.Commands;

public class RefreshTokenCommand : IRequest<Result<AuthTokensDto>>
{
    public string RefreshToken { get; set; } = string.Empty;

    [JsonIgnore] public string? IpAddress { get; set; }
    [JsonIgnore] public string? UserAgent { get; set; }
}
