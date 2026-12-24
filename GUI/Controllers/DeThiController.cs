using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController]
[Route("api/exams")]
[Authorize]
public class DeThiController(DeThiService service) : ApiCoSo
{
    [HttpGet]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult LayDeCuaToi([FromQuery(Name = "keyword")] string? tuKhoa, [FromQuery(Name = "subjectId")] int? maMonHoc,
        [FromQuery(Name = "examPeriodId")] int? maDotThi, [FromQuery(Name = "status")] string? trangThai) =>
        TraVe(service.LayDeCuaToi(tuKhoa, maMonHoc, maDotThi, trangThai));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult XoaDeNhap(int id, [FromQuery] int phienBan) =>
        TraVe(service.XoaDeNhap(id, phienBan));

    [HttpGet("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult LayTheoId(int id) =>
        TraVe(service.LayTheoId(id));

    [HttpGet("{id:int}/history")]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult LayLichSu(int id) =>
        TraVe(service.LayLichSu(id));

    [HttpPost]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult Tao(YeuCauDeThi yeuCau) =>
        TraVe(service.Tao(yeuCau));

    [HttpPut("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult CapNhat(int id, YeuCauDeThi yeuCau) =>
        TraVe(service.CapNhat(id, yeuCau));

    [HttpPost("{id:int}/restore/{so:int}")]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult KhoiPhuc(int id, int so, [FromQuery] int phienBan) =>
        TraVe(service.KhoiPhuc(id, so, phienBan));

    [HttpPost("{id:int}/submit")]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult GuiDuyet(int id, [FromQuery] int? phienBan) =>
        TraVe(service.GuiDuyet(id, phienBan));
}
