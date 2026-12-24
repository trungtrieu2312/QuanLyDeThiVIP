using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController]
[Route("api/subjects")]
[Authorize]
public class MonHocController(MonHocService service) : ApiCoSo
{
    [HttpGet]
    public IActionResult LayTatCa([FromQuery(Name = "departmentId")] int? maBoMon, [FromQuery(Name = "onlyActive")] bool chiHoatDong = false, [FromQuery(Name = "keyword")] string? tuKhoa = null) =>
        TraVe(service.LayTatCa(maBoMon, chiHoatDong, tuKhoa));

    [HttpGet("{id:int}")]
    public IActionResult LayTheoId(int id) =>
        TraVe(service.LayTheoId(id));

    [HttpPost]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult Tao(YeuCauMonHoc yeuCau) =>
        TraVe(service.Tao(yeuCau));

    [HttpPut("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult CapNhat(int id, YeuCauMonHoc yeuCau) =>
        TraVe(service.CapNhat(id, yeuCau));

    [HttpPut("{id:int}/active")]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult DatHoatDong(int id, YeuCauKichHoat yeuCau) =>
        TraVe(service.DatHoatDong(id, yeuCau));
}
