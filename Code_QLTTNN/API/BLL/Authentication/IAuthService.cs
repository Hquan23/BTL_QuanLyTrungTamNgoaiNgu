using Model.Authentication;

namespace BLL.Authentication;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task ForgotPasswordAsync(string email, CancellationToken cancellationToken);
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken);
}

public interface IAccessTokenService
{
    AuthResponse Create(UserAccount account);
}

public interface IPasswordResetEmailSender
{
    Task SendAsync(string email, string resetUrl, DateTimeOffset expiresAt, CancellationToken cancellationToken);
}

public sealed class PasswordResetOptions
{
    public string FrontendUrl { get; set; } = "http://localhost:8080/reset-password.html";
    public int TokenLifetimeMinutes { get; set; } = 15;
}

public sealed class AuthException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}
