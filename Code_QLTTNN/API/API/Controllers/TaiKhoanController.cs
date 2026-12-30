using API.Authentication;
using BLL;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Model;

namespace API.Controllers;

[ApiController]
[Route("api/tai-khoan")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class TaiKhoanController(QuanLyTaiKhoanService service) : ControllerBase
{
    [HttpGet, Authorize(Policy = PhanQuyen.XemTaiKhoan)]
    public Task<TrangTaiKhoan> TimKiem([FromQuery] TimTaiKhoanRequest request, CancellationToken ct) =>
        service.TimKiemAsync(request, ct);

    [HttpGet("vai-tro"), Authorize(Policy = PhanQuyen.XemTaiKhoan)]
    public Task<IEnumerable<VaiTroDto>> LayVaiTro(CancellationToken ct) => service.LayVaiTroAsync(ct);

    [HttpPost, Authorize(Policy = PhanQuyen.TaoTaiKhoan)]
    [ProducesResponseType(typeof(TaiKhoanDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<TaiKhoanDto>> Tao(TaoTaiKhoanRequest request, CancellationToken ct) =>
        StatusCode(StatusCodes.Status201Created, await service.TaoAsync(request, ct));

    [HttpPut("{maTaiKhoan:long}"), Authorize(Policy = PhanQuyen.CapNhatTaiKhoan)]
    public Task<TaiKhoanDto> CapNhat(long maTaiKhoan, CapNhatTaiKhoanRequest request, CancellationToken ct) =>
        service.CapNhatAsync(User.MaTaiKhoan(), maTaiKhoan, request, ct);

    [HttpPatch("{maTaiKhoan:long}/trang-thai"), Authorize(Policy = PhanQuyen.DoiTrangThai)]
    public async Task<IActionResult> DoiTrangThai(long maTaiKhoan, TrangThaiTaiKhoanRequest request, CancellationToken ct)
    {
        await service.DoiTrangThaiAsync(User.MaTaiKhoan(), maTaiKhoan, request.DangHoatDong!.Value, ct);
        return NoContent();
    }
}
