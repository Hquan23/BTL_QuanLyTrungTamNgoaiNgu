using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using API.Authentication;
using BLL;
using DAL;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Model;

namespace API.Tests;

public sealed partial class AuthApiTests(SqlTestDatabase database) : IClassFixture<SqlTestDatabase>
{
    private const string MatKhau = "Student_Example_2026!";
    private const string MatKhauMoi = "Replacement_Example_2026!";

    private static RegisterRequest Registration()
    {
        var suffix = Guid.NewGuid().ToString("N");
        return new RegisterRequest
        {
            TenDangNhap = "hv_" + suffix,
            Email = suffix + "@example.test",
            HoTen = "Nguyễn Học Viên",
            MatKhau = MatKhau
        };
    }

    private static async Task<AuthResponse> RegisterAsync(HttpClient client, RegisterRequest request)
    {
        var response = await client.PostAsJsonAsync("/api/auth/register", request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    private static void Authenticate(HttpClient client, string token) => client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

    [SqlFact]
    public async Task Register_creates_student_profile_and_hashed_password()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var request = Registration();
        var auth = await RegisterAsync(client, request);
        Assert.Equal(RoleNames.Student, auth.TaiKhoan.KyHieuVaiTro);
        await using var connection = new SqlConnection(database.ConnectionString);
        var row = await connection.QuerySingleAsync<(string MatKhauMaHoa, string HoTen)>("""
            SELECT a.MatKhauMaHoa, h.HoTen FROM dbo.TaiKhoan a
            JOIN dbo.HocVien h ON h.MaTaiKhoan = a.MaTaiKhoan
            WHERE a.MaTaiKhoan = @MaTaiKhoan
            """, new { auth.TaiKhoan.MaTaiKhoan });
        Assert.NotEqual(MatKhau, row.MatKhauMaHoa);
        Assert.Equal(request.HoTen, row.HoTen);
        Authenticate(client, auth.TokenTruyCap);
        var me = await client.GetFromJsonAsync<UserInfo>("/api/auth/me");
        Assert.Equal(auth.TaiKhoan, me);
    }

    [SqlFact]
    public async Task Register_rejects_duplicate_username_or_email_without_partial_profiles()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var request = Registration();
        await RegisterAsync(client, request);
        var duplicateUsername = await client.PostAsJsonAsync("/api/auth/register", new { request.TenDangNhap, email = Guid.NewGuid() + "@example.test", request.HoTen, MatKhau });
        var duplicateEmail = await client.PostAsJsonAsync("/api/auth/register", new { tenDangNhap = "hv_" + Guid.NewGuid().ToString("N"), request.Email, request.HoTen, MatKhau });
        Assert.Equal(HttpStatusCode.Conflict, duplicateUsername.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicateEmail.StatusCode);
        await using var connection = new SqlConnection(database.ConnectionString);
        Assert.Equal(1, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.HocVien WHERE Email = @Email", new { request.Email }));
    }

    [SqlFact]
    public async Task Self_registration_uses_student_role()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var request = Registration();
        var response = await client.PostAsJsonAsync("/api/auth/register", new { request.TenDangNhap, request.Email, request.HoTen, request.MatKhau, kyHieuVaiTro = RoleNames.Admin });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(RoleNames.Student, (await response.Content.ReadFromJsonAsync<AuthResponse>())!.TaiKhoan.KyHieuVaiTro);
    }

    [SqlFact]
    public async Task Login_accepts_normalized_username_and_rejects_wrong_password()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var request = Registration();
        var registered = await RegisterAsync(client, request);
        var valid = await client.PostAsJsonAsync("/api/auth/login", new
        {
            tenDangNhap = "  " + request.TenDangNhap.ToUpperInvariant() + "  ",
            matKhau = MatKhau
        });
        var invalid = await client.PostAsJsonAsync("/api/auth/login", new { request.TenDangNhap, matKhau = "wrong-password" });
        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, invalid.StatusCode);
        Assert.Equal("application/problem+json", invalid.Content.Headers.ContentType?.MediaType);
        var error = await invalid.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(401, error.GetProperty("status").GetInt32());
        Assert.Equal("Thông tin đăng nhập không hợp lệ hoặc tài khoản đã bị khóa.", error.GetProperty("title").GetString());
        Assert.False(string.IsNullOrWhiteSpace(error.GetProperty("traceId").GetString()));

        // Đọc trực tiếp JSON để phát hiện thay đổi tên trường kể cả khi DTO cũng bị đổi.
        var body = await valid.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("tokenTruyCap").GetString()));
        Assert.True(body.GetProperty("ngayHetHan").GetDateTimeOffset() > factory.Clock.GetUtcNow());
        var taiKhoan = body.GetProperty("taiKhoan");
        Assert.Equal(registered.TaiKhoan.MaTaiKhoan, taiKhoan.GetProperty("maTaiKhoan").GetInt64());
        Assert.Equal(request.TenDangNhap, taiKhoan.GetProperty("tenDangNhap").GetString());
        Assert.Equal(request.Email, taiKhoan.GetProperty("email").GetString());
        Assert.Equal(request.HoTen, taiKhoan.GetProperty("hoTen").GetString());
        Assert.Equal(RoleNames.Student, taiKhoan.GetProperty("kyHieuVaiTro").GetString());
        Assert.False(taiKhoan.TryGetProperty("matKhau", out _));
        Assert.False(taiKhoan.TryGetProperty("matKhauMaHoa", out _));
        Assert.False(taiKhoan.TryGetProperty("securityStamp", out _));
    }

    [SqlFact]
    public async Task Locked_or_deleted_accounts_cannot_login_or_use_existing_sessions()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        foreach (var column in new[] { "DangHoatDong", "DaXoa" })
        {
            var request = Registration();
            var auth = await RegisterAsync(client, request);
            await using var connection = new SqlConnection(database.ConnectionString);
            await connection.ExecuteAsync($"UPDATE dbo.TaiKhoan SET {column} = @Value WHERE MaTaiKhoan = @MaTaiKhoan", new { Value = column == "DaXoa", auth.TaiKhoan.MaTaiKhoan });
            Authenticate(client, auth.TokenTruyCap);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login", new { request.TenDangNhap, MatKhau })).StatusCode);
            client.DefaultRequestHeaders.Authorization = null;
        }
    }

    [SqlFact]
    public async Task Forgot_password_returns_same_response_for_existing_and_unknown_email()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var request = Registration();
        await RegisterAsync(client, request);
        var existing = await client.PostAsJsonAsync("/api/auth/forgot-password", new { request.Email });
        var unknown = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = Guid.NewGuid() + "@example.test" });
        Assert.Equal(HttpStatusCode.Accepted, existing.StatusCode);
        Assert.Equal(existing.StatusCode, unknown.StatusCode);
        Assert.Equal(await existing.Content.ReadAsStringAsync(), await unknown.Content.ReadAsStringAsync());
        var body = await existing.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("thongBao", Assert.Single(body.EnumerateObject()).Name);
        Assert.Single(factory.Emails.Messages);
        await using var connection = new SqlConnection(database.ConnectionString);
        var hash = await connection.QuerySingleAsync<string>("SELECT TokenHash FROM dbo.TokenDatLaiMatKhau WHERE MaTaiKhoan = (SELECT MaTaiKhoan FROM dbo.TaiKhoan WHERE Email = @Email)", new { request.Email });
        Assert.Equal(AuthService.HashToken(factory.Emails.LastToken), hash);
        Assert.NotEqual(factory.Emails.LastToken, hash);
    }

    [SqlFact]
    public async Task Reset_password_changes_login_revokes_sessions_and_consumes_all_reset_links()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var request = Registration();
        var original = await RegisterAsync(client, request);
        await client.PostAsJsonAsync("/api/auth/forgot-password", new { request.Email });
        var firstToken = factory.Emails.LastToken;
        await client.PostAsJsonAsync("/api/auth/forgot-password", new { request.Email });
        var secondToken = factory.Emails.LastToken;
        var reset = await client.PostAsJsonAsync("/api/auth/reset-password", new { token = firstToken, matKhauMoi = MatKhauMoi });
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);
        var body = await reset.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("thongBao").GetString()));
        foreach (var token in new[] { firstToken, secondToken })
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/auth/reset-password", new { token, MatKhauMoi })).StatusCode);
        Authenticate(client, original.TokenTruyCap);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        client.DefaultRequestHeaders.Authorization = null;
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/login", new { request.TenDangNhap, MatKhau })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/login", new { request.TenDangNhap, matKhau = MatKhauMoi })).StatusCode);
    }

    [SqlFact]
    public async Task Expired_reset_link_does_not_change_password()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var request = Registration();
        await RegisterAsync(client, request);
        await client.PostAsJsonAsync("/api/auth/forgot-password", new { request.Email });
        factory.Clock.Advance(TimeSpan.FromHours(1));
        var response = await client.PostAsJsonAsync("/api/auth/reset-password", new { token = factory.Emails.LastToken, MatKhauMoi });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/login", new { request.TenDangNhap, MatKhau })).StatusCode);
    }

    [SqlFact]
    public async Task Concurrent_reset_requests_only_change_password_once()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var request = Registration();
        await RegisterAsync(client, request);
        await client.PostAsJsonAsync("/api/auth/forgot-password", new { request.Email });
        using var scope = factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IAccountRepository>();
        var hash = AuthService.HashToken(factory.Emails.LastToken);
        var outcomes = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => repository.DatLaiMatKhauAsync(hash, "replacement-hash-for-concurrency-test", DateTimeOffset.UtcNow, CancellationToken.None)));
        Assert.Equal(1, outcomes.Count(success => success));
    }

    [SqlFact]
    public async Task Logout_revokes_all_existing_sessions()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var request = Registration();
        var auth = await RegisterAsync(client, request);
        Authenticate(client, auth.TokenTruyCap);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        var login = await client.PostAsJsonAsync("/api/auth/login", new { request.TenDangNhap, MatKhau });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [SqlFact]
    public async Task Jwt_validation_checks_expiration_and_audience()
    {
        await using var factory = new AuthApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var auth = await RegisterAsync(client, Registration());
        var options = factory.Services.GetRequiredService<JwtOptions>();
        var claims = new JwtSecurityTokenHandler().ReadJwtToken(auth.TokenTruyCap).Claims
            .Where(claim => claim.Type is "sub" or "unique_name" or "jti" or "role" or "security_stamp");
        foreach (var expired in new[] { true, false })
        {
            var token = new JwtSecurityToken(options.Issuer, expired ? options.Audience : "other-client", claims,
                DateTime.UtcNow.AddHours(-2), expired ? DateTime.UtcNow.AddHours(-1) : DateTime.UtcNow.AddMinutes(10),
                new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey)), SecurityAlgorithms.HmacSha256));
            Authenticate(client, new JwtSecurityTokenHandler().WriteToken(token));
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        }
    }
}
