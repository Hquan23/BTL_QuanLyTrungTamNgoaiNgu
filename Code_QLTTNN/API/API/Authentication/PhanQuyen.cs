using System.Security.Claims;
using Model;
using static Model.RoleNames;

namespace API.Authentication;

public static class PhanQuyen
{
    public const string XemTaiKhoan = "TaiKhoan.Xem";
    public const string TaoTaiKhoan = "TaiKhoan.Tao";
    public const string CapNhatTaiKhoan = "TaiKhoan.CapNhat";
    public const string DoiTrangThai = "TaiKhoan.DoiTrangThai";
    public const string XemLop = "LopHoc.Xem";
    public const string XemDanhSachHocVien = "LopHoc.XemDanhSachHocVien";
    public const string XemHoSo = "HoSo.Xem";

    // API và menu lấy quyền từ cùng một bảng màn hình.hành động.
    private static readonly Dictionary<string, string[]> VaiTroTheoQuyen = new()
    {
        [XemTaiKhoan] = [Admin],
        [TaoTaiKhoan] = [Admin],
        [CapNhatTaiKhoan] = [Admin],
        [DoiTrangThai] = [Admin],
        [XemLop] = [Admin, Teacher, Student],
        [XemDanhSachHocVien] = [Admin, Teacher],
        [XemHoSo] = [Admin, Teacher, Student]
    };

    public static void DangKyQuyen(this IServiceCollection services) => services.AddAuthorization(options =>
    {
        foreach (var (quyen, vaiTro) in VaiTroTheoQuyen)
            options.AddPolicy(quyen, policy => policy.RequireAuthenticatedUser().RequireRole(vaiTro));
    });

    public static long MaTaiKhoan(this ClaimsPrincipal user) => long.Parse(user.FindFirstValue("sub")!);
    public static string KyHieuVaiTro(this ClaimsPrincipal user) => user.FindFirstValue("role")!;

    public static QuyenTruyCap LayQuyen(string kyHieuVaiTro) => new(kyHieuVaiTro,
        VaiTroTheoQuyen.Where(q => q.Value.Contains(kyHieuVaiTro))
            .Select(q => q.Key.Split('.'))
            .GroupBy(q => q[0])
            .ToDictionary(g => g.Key, g => g.Select(q => q[1]).ToArray()));
}
