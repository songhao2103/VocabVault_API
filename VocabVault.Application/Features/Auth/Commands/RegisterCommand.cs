using MediatR;
using System.Text.Json.Serialization;
using VocabVault.Application.Features.Auth.Dtos;
using VocabVault.Domain.Common.Results;

namespace VocabVault.Application.Features.Auth.Commands;

public class RegisterCommand : IRequest<Result<LoginDto>>
{
    public string Email { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;

    // Controller tự gán từ HttpContext, client không gửi.
    [JsonIgnore] public string? IpAddress { get; set; }
    [JsonIgnore] public string? UserAgent { get; set; }
}
