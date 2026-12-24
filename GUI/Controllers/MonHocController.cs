using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController]
[Route("api/subjects")]
[Authorize]
public class MonHocController(MonHocBLL monHocBLL) : ApiCoSo
{
    [HttpGet]
    public IActionResult LayTatCa([FromQuery(Name = "departmentId")] int? maBoMon, [FromQuery(Name = "onlyActive")] bool chiHoatDong = false, [FromQuery(Name = "keyword")] string? tuKhoa = null) =>
        TraVe(monHocBLL.LayTatCa(maBoMon, chiHoatDong, tuKhoa));

    [HttpGet("{id:int}")]
    public IActionResult LayTheoId(int id) =>
        TraVe(monHocBLL.LayTheoId(id));

    [HttpPost]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult Tao(YeuCauMonHocDTO yeuCau) =>
        TraVe(monHocBLL.Tao(yeuCau));

    [HttpPut("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult CapNhat(int id, YeuCauMonHocDTO yeuCau) =>
        TraVe(monHocBLL.CapNhat(id, yeuCau));

    [HttpPut("{id:int}/active")]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult DatHoatDong(int id, YeuCauKichHoatDTO yeuCau) =>
        TraVe(monHocBLL.DatHoatDong(id, yeuCau));
}
