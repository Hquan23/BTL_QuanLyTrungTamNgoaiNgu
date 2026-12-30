using System.ComponentModel.DataAnnotations;

namespace Model;

public class CapNhatTaiKhoanRequest
{
    [Required, RegularExpression(@"^[a-zA-Z0-9_.-]{3,50}$")]
    public string TenDangNhap { get; init; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; init; } = string.Empty;

    [Required, AllowedValues(RoleNames.Admin, RoleNames.Teacher, RoleNames.Student)]
    public string KyHieuVaiTro { get; init; } = string.Empty;

    [StringLength(150)]
    public string? HoTen { get; init; }
}

public sealed class TaoTaiKhoanRequest : CapNhatTaiKhoanRequest
{
    [Required, StringLength(128, MinimumLength = 12)]
    public string MatKhau { get; init; } = string.Empty;
}

public sealed class TrangThaiTaiKhoanRequest
{
    [Required]
    public bool? DangHoatDong { get; init; }
}

public sealed class TimTaiKhoanRequest
{
    [StringLength(150)]
    public string? TuKhoa { get; init; }

    [Range(1, int.MaxValue)]
    public int Trang { get; init; } = 1;

    [Range(1, 100)]
    public int KichThuocTrang { get; init; } = 20;
}

public sealed record TaiKhoanDto(long MaTaiKhoan, string TenDangNhap, string Email, string HoTen,
    string KyHieuVaiTro, bool DangHoatDong);
public sealed record TrangTaiKhoan(int Trang, int KichThuocTrang, long TongSo, IEnumerable<TaiKhoanDto> DuLieu);
public sealed record VaiTroDto(int MaVaiTro, string KyHieuVaiTro, string TenVaiTro);
public sealed record LopHocDto(long MaLop, string MaLopHoc, string TenLopHoc, string TrangThai);
public sealed record HocVienTrongLop(long MaHV, string MaHocVien, string HoTen);
public sealed record QuyenTruyCap(string KyHieuVaiTro, IReadOnlyDictionary<string, string[]> ManHinh);
