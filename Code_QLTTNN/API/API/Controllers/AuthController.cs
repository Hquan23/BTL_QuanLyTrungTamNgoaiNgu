using BLL.Authentication;
using DAL.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Model.Authentication;

namespace API.Controllers;

[ApiController]
[Route("api/auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(IAuthService auth, IAccountRepository accounts) : ControllerBase
{
    [HttpPost("register"), AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var response = await auth.RegisterAsync(request, cancellationToken);
        return Created("/api/auth/me", response);
    }

    [HttpPost("login"), AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken) =>
        Ok(await auth.LoginAsync(request, cancellationToken));

    [HttpPost("forgot-password"), AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        await auth.ForgotPasswordAsync(request.Email, cancellationToken);
        return Accepted(new { message = "Nếu email thuộc tài khoản đang hoạt động, hướng dẫn đặt lại mật khẩu sẽ được gửi đến bạn." });
    }

    [HttpPost("reset-password"), AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await auth.ResetPasswordAsync(request, cancellationToken);
        return Ok(new { message = "Đã đặt lại mật khẩu. Vui lòng đăng nhập bằng mật khẩu mới." });
    }

    [HttpGet("me"), Authorize]
    public async Task<ActionResult<UserInfo>> Me(CancellationToken cancellationToken)
    {
        var account = await accounts.FindByIdAsync(long.Parse(User.FindFirst("sub")!.Value), cancellationToken);
        return account is null ? Unauthorized() : Ok(account.ToUserInfo());
    }

    [HttpPost("logout"), Authorize]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await accounts.RevokeSessionsAsync(long.Parse(User.FindFirst("sub")!.Value), cancellationToken);
        return NoContent();
    }
}
