using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VocabVault.Application.Features.Auth.Commands;
using VocabVault_API.Abstractions;

namespace VocabVault.Api.Controllers;

public class AuthController : ApiController
{
    public AuthController(IMediator mediator) : base(mediator)
    {
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Create(LoginCommand loginCommand, CancellationToken cancellationToken)
    {
        loginCommand.IpAddress = ClientIp;
        loginCommand.UserAgent = ClientUserAgent;
        var result = await _mediator.Send(loginCommand, cancellationToken);
        return FromResult(result);
    }

    /// <summary>
    /// Đăng ký tài khoản bằng email + tên + mật khẩu. Thành công trả về token như login.
    /// </summary>
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(RegisterCommand command, CancellationToken cancellationToken)
    {
        command.IpAddress = ClientIp;
        command.UserAgent = ClientUserAgent;
        var result = await _mediator.Send(command, cancellationToken);
        return FromResult(result);
    }

    /// <summary>
    /// Đổi refresh token lấy cặp access token + refresh token mới. Refresh token cũ bị thu hồi.
    /// </summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh(RefreshTokenCommand command, CancellationToken cancellationToken)
    {
        command.IpAddress = ClientIp;
        command.UserAgent = ClientUserAgent;
        var result = await _mediator.Send(command, cancellationToken);
        return FromResult(result);
    }

    /// <summary>
    /// Thu hồi refresh token. Cho phép gọi cả khi access token đã hết hạn.
    /// </summary>
    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout(LogoutCommand command, CancellationToken cancellationToken)
    {
        command.IpAddress = ClientIp;
        var result = await _mediator.Send(command, cancellationToken);
        return FromResult(result);
    }

    /// <summary>
    /// Đăng nhập bằng Google ID token. Lần đầu sẽ tự tạo tài khoản. Thành công trả về token như login.
    /// </summary>
    [HttpPost("google")]
    [AllowAnonymous]
    public async Task<IActionResult> GoogleLogin(GoogleLoginCommand command, CancellationToken cancellationToken)
    {
        command.IpAddress = ClientIp;
        command.UserAgent = ClientUserAgent;
        var result = await _mediator.Send(command, cancellationToken);
        return FromResult(result);
    }

    private string? ClientIp => HttpContext.Connection.RemoteIpAddress?.ToString();

    private string? ClientUserAgent
    {
        get
        {
            var userAgent = Request.Headers.UserAgent.ToString();
            if (string.IsNullOrWhiteSpace(userAgent)) return null;
            return userAgent.Length > 512 ? userAgent[..512] : userAgent;
        }
    }


}
