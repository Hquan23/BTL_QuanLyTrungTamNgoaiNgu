using API.Authentication;
using BLL;
using DAL;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Model;

namespace API.Controllers;

[ApiController]
[Route("api/auth")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AuthController(IAuthService auth, IAccountRepository accounts) : ControllerBase
{
    [HttpPost("register"), AllowAnonymous, EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var response = await auth.RegisterAsync(request, cancellationToken);
        return Created("/api/auth/me", response);
    }

    [HttpPost("login"), AllowAnonymous, EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await auth.LoginAsync(request, cancellationToken));
        }
        catch (AuthException ex) when (ex.StatusCode == StatusCodes.Status401Unauthorized)
        {
            return Unauthorized(new ProblemDetails
            {
                Status = ex.StatusCode,
                Title = ex.Message,
                Extensions = { ["traceId"] = HttpContext.TraceIdentifier }
            });
        }
    }

    [HttpPost("forgot-password"), AllowAnonymous, EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(AuthMessageResponse), StatusCodes.Status202Accepted)]
    public async Task<ActionResult<AuthMessageResponse>> ForgotPassword(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        await auth.ForgotPasswordAsync(request.Email, cancellationToken);
        return Accepted(new AuthMessageResponse("Nếu email thuộc tài khoản đang hoạt động, hướng dẫn đặt lại mật khẩu sẽ được gửi đến bạn."));
    }

    [HttpPost("reset-password"), AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<ActionResult<AuthMessageResponse>> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await auth.ResetPasswordAsync(request, cancellationToken);
        return Ok(new AuthMessageResponse("Đã đặt lại mật khẩu. Vui lòng đăng nhập bằng mật khẩu mới."));
    }

    [HttpGet("quyen"), Authorize(Policy = PhanQuyen.XemHoSo)]
    public ActionResult<QuyenTruyCap> Quyen() => Ok(PhanQuyen.LayQuyen(User.KyHieuVaiTro()));

    [HttpGet("me"), Authorize(Policy = PhanQuyen.XemHoSo)]
    public async Task<ActionResult<UserInfo>> Me(CancellationToken cancellationToken)
    {
        var account = await accounts.TimTheoMaTaiKhoanAsync(User.MaTaiKhoan(), cancellationToken);
        return account is null ? Unauthorized() : Ok(account.ToUserInfo());
    }

    [HttpPost("logout"), Authorize]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await accounts.ThuHoiPhienDangNhapAsync(User.MaTaiKhoan(), cancellationToken);
        return NoContent();
    }
}
