using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController]
[Route("api/exams")]
[Authorize]
public class DeThiController(DeThiBLL deThiBLL) : ApiCoSo
{
    [HttpGet]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult LayDeCuaToi([FromQuery(Name = "keyword")] string? tuKhoa, [FromQuery(Name = "subjectId")] int? maMonHoc,
        [FromQuery(Name = "examPeriodId")] int? maDotThi, [FromQuery(Name = "status")] string? trangThai) =>
        TraVe(deThiBLL.LayDeCuaToi(tuKhoa, maMonHoc, maDotThi, trangThai));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult XoaDeNhap(int id, [FromQuery] int phienBan) =>
        TraVe(deThiBLL.XoaDeNhap(id, phienBan));

    [HttpGet("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult LayTheoId(int id) =>
        TraVe(deThiBLL.LayTheoId(id));

    [HttpGet("{id:int}/history")]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult LayLichSu(int id) =>
        TraVe(deThiBLL.LayLichSu(id));

    [HttpPost]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult Tao(YeuCauDeThiDTO yeuCau) =>
        TraVe(deThiBLL.Tao(yeuCau));

    [HttpPut("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult CapNhat(int id, YeuCauDeThiDTO yeuCau) =>
        TraVe(deThiBLL.CapNhat(id, yeuCau));

    [HttpPost("{id:int}/restore/{so:int}")]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult KhoiPhuc(int id, int so, [FromQuery] int phienBan) =>
        TraVe(deThiBLL.KhoiPhuc(id, so, phienBan));

    [HttpPost("{id:int}/submit")]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult GuiDuyet(int id, [FromQuery] int? phienBan) =>
        TraVe(deThiBLL.GuiDuyet(id, phienBan));
}
