using System.ComponentModel.DataAnnotations;

namespace Model;

public sealed class RegisterRequest
{
    [Required, RegularExpression(@"^[a-zA-Z0-9_.-]{3,50}$", ErrorMessage = "Tên đăng nhập gồm 3–50 chữ, số hoặc ký tự _ . -")]
    public string TenDangNhap { get; init; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(150)]
    public string HoTen { get; init; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 12)]
    public string MatKhau { get; init; } = string.Empty;
}

public sealed class LoginRequest
{
    [Required, StringLength(50)]
    public string TenDangNhap { get; init; } = string.Empty;

    [Required, StringLength(128)]
    public string MatKhau { get; init; } = string.Empty;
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
    public string MatKhauMoi { get; init; } = string.Empty;
}

public sealed record UserInfo(long MaTaiKhoan, string TenDangNhap, string Email, string HoTen, string KyHieuVaiTro);
public sealed record AuthResponse(string TokenTruyCap, DateTimeOffset NgayHetHan, UserInfo TaiKhoan);
public sealed record AuthMessageResponse(string ThongBao);

public static class RoleNames
{
    public const string Admin = "ADMIN";
    public const string Teacher = "TEACHER";
    public const string Student = "STUDENT";
}
