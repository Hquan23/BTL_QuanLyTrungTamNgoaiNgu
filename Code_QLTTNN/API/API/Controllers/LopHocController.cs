using API.Authentication;
using DAL;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Model;

namespace API.Controllers;

[ApiController]
[Route("api/lop-hoc")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class LopHocController(PhamViLopHocRepository repository) : ControllerBase
{
    [HttpGet, Authorize(Policy = PhanQuyen.XemLop)]
    public Task<IEnumerable<LopHocDto>> LayLop(CancellationToken ct) =>
        repository.LayLopAsync(User.MaTaiKhoan(), User.KyHieuVaiTro(), ct);

    [HttpGet("{maLop:long}/hoc-vien"), Authorize(Policy = PhanQuyen.XemDanhSachHocVien)]
    public async Task<ActionResult<IEnumerable<HocVienTrongLop>>> LayHocVien(long maLop, CancellationToken ct)
    {
        var hocVien = await repository.LayHocVienAsync(User.MaTaiKhoan(), User.KyHieuVaiTro(), maLop, ct);
        return hocVien is null ? NotFound() : Ok(hocVien);
    }
}
