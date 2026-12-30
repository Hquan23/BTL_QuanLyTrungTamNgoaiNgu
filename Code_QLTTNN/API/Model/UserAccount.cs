namespace Model;

public sealed record UserAccount
{
    public long MaTaiKhoan { get; init; }
    public string TenDangNhap { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string HoTen { get; init; } = string.Empty;
    public string MatKhauMaHoa { get; init; } = string.Empty;
    public string KyHieuVaiTro { get; init; } = RoleNames.Student;
    public bool DangHoatDong { get; init; } = true;
    public bool DaXoa { get; init; }
    public Guid SecurityStamp { get; init; } = Guid.NewGuid();

    public override string ToString() => $"UserAccount {MaTaiKhoan}";

    public UserInfo ToUserInfo() => new(MaTaiKhoan, TenDangNhap, Email, HoTen, KyHieuVaiTro);
}
