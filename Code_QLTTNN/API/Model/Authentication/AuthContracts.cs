using System.ComponentModel.DataAnnotations;

namespace Model.Authentication;

public sealed class RegisterRequest
{
    [Required, RegularExpression(@"^[a-zA-Z0-9_.-]{3,50}$", ErrorMessage = "Tên đăng nhập gồm 3–50 chữ, số hoặc ký tự _ . -")]
    public string Username { get; init; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(150)]
    public string FullName { get; init; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 12)]
    public string Password { get; init; } = string.Empty;
}

public sealed class LoginRequest
{
    [Required, StringLength(50)]
    public string Username { get; init; } = string.Empty;

    [Required, StringLength(128)]
    public string Password { get; init; } = string.Empty;
}

public sealed class ForgotPasswordRequest
{
    [Required, EmailAddress, StringLength(150)]
    public string Email { get; init; } = string.Empty;
}

public sealed class ResetPasswordRequest
{
    [Required, StringLength(128)]
    public string Token { get; init; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 12)]
    public string NewPassword { get; init; } = string.Empty;
}

public sealed record UserInfo(long Id, string Username, string Email, string FullName, string Role);
public sealed record AuthResponse(string AccessToken, DateTimeOffset ExpiresAt, UserInfo User);

public static class RoleNames
{
    public const string Admin = "ADMIN";
    public const string Teacher = "TEACHER";
    public const string Student = "STUDENT";
}
