using System.Net;
using System.Net.Http.Json;
using Dapper;
using Microsoft.Data.SqlClient;
using Model;

namespace API.Tests;

public sealed partial class AuthApiTests
{
    private static async Task<AuthResponse> DangNhapAsync(HttpClient client, string tenDangNhap)
    {
        var response = await client.PostAsJsonAsync("/api/auth/login", new { tenDangNhap, MatKhau });
        response.EnsureSuccessStatusCode();
        var auth = (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
        Authenticate(client, auth.TokenTruyCap);
        return auth;
    }

    private async Task<AuthResponse> DangNhapAdminAsync(HttpClient client)
    {
        await using var connection = new SqlConnection(database.ConnectionString);
        var tenAdmin = await connection.QuerySingleOrDefaultAsync<string>("""
            SELECT a.TenDangNhap FROM dbo.TaiKhoan a JOIN dbo.VaiTro v ON v.MaVaiTro = a.MaVaiTro
            WHERE v.KyHieuVaiTro = 'ADMIN';
            """);
        if (tenAdmin is not null) return await DangNhapAsync(client, tenAdmin);

        // Các bài cùng lớp dùng chung cơ sở dữ liệu riêng và chỉ khởi tạo một quản trị viên.
        var registered = await RegisterAsync(client, Registration());
        var script = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Schema", "KhoiTaoQuanTriVien.sql"));
        var sql = script[script.IndexOf("SET XACT_ABORT", StringComparison.Ordinal)..];
        await connection.ExecuteAsync(sql, registered.TaiKhoan);
        var error = await Assert.ThrowsAsync<SqlException>(() => connection.ExecuteAsync(sql, registered.TaiKhoan));
        Assert.Equal(50001, error.Number);
        return await DangNhapAsync(client, registered.TaiKhoan.TenDangNhap);
    }

    private static async Task<TaiKhoanDto> TaoBangAdminAsync(HttpClient admin, string vaiTro, string ten)
    {
        var response = await admin.PostAsJsonAsync("/api/tai-khoan", new
        {
            tenDangNhap = ten, email = ten + "@example.test", hoTen = "Trần Minh", kyHieuVaiTro = vaiTro, MatKhau
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.DoesNotContain("matKhau", await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<TaiKhoanDto>())!;
    }

    [SqlFact]
    public async Task Admin_quan_ly_tai_khoan_va_khong_tu_khoa()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var admin = factory.CreateClient();
        var auth = await DangNhapAdminAsync(admin);
        var quyen = await admin.GetFromJsonAsync<QuyenTruyCap>("/api/auth/quyen");
        Assert.Contains("Tao", quyen!.ManHinh["TaiKhoan"]);
        var roles = await admin.GetFromJsonAsync<VaiTroDto[]>("/api/tai-khoan/vai-tro");
        Assert.Equal(new[] { "ADMIN", "TEACHER", "STUDENT" }, roles!.Select(r => r.KyHieuVaiTro));
        var ten = Guid.NewGuid().ToString("N");
        await TaoBangAdminAsync(admin, RoleNames.Student, ten + "1");
        var gv = await TaoBangAdminAsync(admin, RoleNames.Teacher, ten + "2");
        var page = await admin.GetFromJsonAsync<TrangTaiKhoan>($"/api/tai-khoan?tuKhoa={ten}&trang=2&kichThuocTrang=1");
        Assert.Equal(2, page!.TongSo);
        Assert.Equal(gv, Assert.Single(page.DuLieu));
        var update = new { gv.TenDangNhap, gv.Email, gv.KyHieuVaiTro, gv.HoTen };
        var duplicate = await admin.PostAsJsonAsync("/api/tai-khoan", new { gv.TenDangNhap, gv.Email, gv.KyHieuVaiTro, gv.HoTen, MatKhau });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        var path = $"/api/tai-khoan/{auth.TaiKhoan.MaTaiKhoan}";
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PutAsJsonAsync(path, update)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PatchAsJsonAsync(path + "/trang-thai", new { dangHoatDong = false })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.GetAsync("/api/tai-khoan?trang=0")).StatusCode);
    }

    [SqlFact]
    public async Task Doi_vai_tro_va_khoa_thu_hoi_phien_va_lien_ket_cu()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var admin = factory.CreateClient();
        await DangNhapAdminAsync(admin);
        using var client = factory.CreateClient();
        var hv = await RegisterAsync(client, Registration());
        Authenticate(client, hv.TokenTruyCap);
        await client.PostAsJsonAsync("/api/auth/forgot-password", new { hv.TaiKhoan.Email });
        var path = $"/api/tai-khoan/{hv.TaiKhoan.MaTaiKhoan}";
        var gv = new { hv.TaiKhoan.TenDangNhap, hv.TaiKhoan.Email, kyHieuVaiTro = "TEACHER", hoTen = "Nguyễn An" };
        Assert.Equal(HttpStatusCode.OK, (await admin.PutAsJsonAsync(path, gv)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        var reset = await client.PostAsJsonAsync("/api/auth/reset-password", new { token = factory.Emails.LastToken, MatKhauMoi });
        Assert.Equal(HttpStatusCode.BadRequest, reset.StatusCode);
        var auth = await DangNhapAsync(client, gv.TenDangNhap);
        Assert.Equal(gv.hoTen, auth.TaiKhoan.HoTen);
        Assert.Equal(RoleNames.Teacher, auth.TaiKhoan.KyHieuVaiTro);
        var status = path + "/trang-thai";
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PatchAsJsonAsync(status, new { dangHoatDong = false })).StatusCode);
        var login = await client.PostAsJsonAsync("/api/auth/login", new { gv.TenDangNhap, MatKhau });
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PatchAsJsonAsync(status, new { dangHoatDong = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        await DangNhapAsync(client, gv.TenDangNhap);
    }

    [SqlFact]
    public async Task Giao_vien_va_hoc_vien_chi_xem_du_lieu_trong_pham_vi()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var admin = factory.CreateClient();
        using var gv = factory.CreateClient();
        using var hv = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await hv.GetAsync("/api/tai-khoan")).StatusCode);
        await DangNhapAdminAsync(admin);
        var teacher = await TaoBangAdminAsync(admin, RoleNames.Teacher, Guid.NewGuid().ToString("N"));
        await DangNhapAsync(gv, teacher.TenDangNhap);
        var student = await RegisterAsync(hv, Registration());
        Authenticate(hv, student.TokenTruyCap);
        await using var connection = new SqlConnection(database.ConnectionString);
        var lop = await connection.QuerySingleAsync<(long A, long B)>("""
            INSERT dbo.KhoaHoc(KyHieuKhoaHoc,TenKhoaHoc,ThoiLuongGio,HocPhi) VALUES ('KH1','K1',30,100);
            DECLARE @kh BIGINT = SCOPE_IDENTITY();
            INSERT dbo.LopHoc(MaKhoaHoc,MaLopHoc,TenLopHoc,SiSoToiDa,NgayBatDau,NgayKetThuc)
                VALUES (@kh,'A','A',20,'20270101','20270301');
            DECLARE @a BIGINT = SCOPE_IDENTITY();
            INSERT dbo.LopHoc(MaKhoaHoc,MaLopHoc,TenLopHoc,SiSoToiDa,NgayBatDau,NgayKetThuc)
                VALUES (@kh,'B','B',20,'20270101','20270301');
            DECLARE @b BIGINT = SCOPE_IDENTITY();
            INSERT dbo.PhanCongGiaoVien(MaGV, MaLop) SELECT MaGV, @a FROM dbo.GiaoVien WHERE MaTaiKhoan = @gv;
            INSERT dbo.GhiDanh(MaHV, MaLop, HocPhiTaiThoiDiemGhiDanh)
                SELECT MaHV, @a, 100 FROM dbo.HocVien WHERE MaTaiKhoan = @hv;
            SELECT @a, @b;
            """, new { gv = teacher.MaTaiKhoan, hv = student.TaiKhoan.MaTaiKhoan });
        foreach (var client in new[] { gv, hv })
        {
            var quyen = await client.GetFromJsonAsync<QuyenTruyCap>("/api/auth/quyen");
            Assert.False(quyen!.ManHinh.ContainsKey("TaiKhoan"));
            Assert.Equal(client == gv, quyen.ManHinh["LopHoc"].Contains("XemDanhSachHocVien"));
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/tai-khoan")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/tai-khoan", new { })).StatusCode);
            var classes = await client.GetFromJsonAsync<LopHocDto[]>("/api/lop-hoc");
            Assert.Equal(lop.A, Assert.Single(classes!).MaLop);
        }
        var path = $"/api/lop-hoc/{lop.A}/hoc-vien";
        var danhSach = await gv.GetFromJsonAsync<HocVienTrongLop[]>(path);
        Assert.Equal(student.TaiKhoan.HoTen, Assert.Single(danhSach!).HoTen);
        Assert.Equal(HttpStatusCode.Forbidden, (await hv.GetAsync(path)).StatusCode);
        var lopKhac = $"/api/lop-hoc/{lop.B}/hoc-vien";
        Assert.Equal(HttpStatusCode.NotFound, (await gv.GetAsync(lopKhac)).StatusCode);
        Assert.Empty((await admin.GetFromJsonAsync<HocVienTrongLop[]>(lopKhac))!);
    }
}
