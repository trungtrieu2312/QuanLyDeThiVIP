using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = VaiTroHeThong.QuanTriVien)]   // cả controller chỉ Admin được vào
public class NguoiDungController(NguoiDungService service) : ApiCoSo
{
    [HttpGet]
    public IActionResult LayTatCa([FromQuery(Name = "keyword")] string? tuKhoa, [FromQuery(Name = "role")] string? vaiTro, [FromQuery(Name = "departmentId")] int? maBoMon) =>
        TraVe(service.LayTatCa(tuKhoa, vaiTro, maBoMon));

    [HttpGet("roles")]
    public IActionResult LayVaiTro() =>
        TraVe(service.LayVaiTro());

    [HttpGet("{id:int}")]
    public IActionResult LayTheoId(int id) =>
        TraVe(service.LayTheoId(id));

    [HttpPost]
    public IActionResult Tao(YeuCauTaoNguoiDung yeuCau) =>
        TraVe(service.Tao(yeuCau));

    [HttpPut("{id:int}")]
    public IActionResult CapNhat(int id, YeuCauSuaNguoiDung yeuCau) =>
        TraVe(service.CapNhat(id, yeuCau));

    [HttpPut("{id:int}/lock")]
    public IActionResult Khoa(int id, YeuCauKhoaNguoiDung yeuCau) =>
        TraVe(service.Khoa(id, yeuCau));

    [HttpPut("{id:int}/reset-password")]
    public IActionResult DatLaiMatKhau(int id, YeuCauDatLaiMatKhau yeuCau) =>
        TraVe(service.DatLaiMatKhau(id, yeuCau));
}
