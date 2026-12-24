using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = VaiTroHeThong.QuanTriVien)]   // cả controller chỉ Admin được vào
public class NguoiDungController(NguoiDungBLL nguoiDungBLL) : ApiCoSo
{
    [HttpGet]
    public IActionResult LayTatCa([FromQuery(Name = "keyword")] string? tuKhoa, [FromQuery(Name = "role")] string? vaiTro, [FromQuery(Name = "departmentId")] int? maBoMon) =>
        TraVe(nguoiDungBLL.LayTatCa(tuKhoa, vaiTro, maBoMon));

    [HttpGet("roles")]
    public IActionResult LayVaiTro() =>
        TraVe(nguoiDungBLL.LayVaiTro());

    [HttpGet("{id:int}")]
    public IActionResult LayTheoId(int id) =>
        TraVe(nguoiDungBLL.LayTheoId(id));

    [HttpPost]
    public IActionResult Tao(YeuCauTaoNguoiDungDTO yeuCau) =>
        TraVe(nguoiDungBLL.Tao(yeuCau));

    [HttpPut("{id:int}")]
    public IActionResult CapNhat(int id, YeuCauSuaNguoiDungDTO yeuCau) =>
        TraVe(nguoiDungBLL.CapNhat(id, yeuCau));

    [HttpPut("{id:int}/lock")]
    public IActionResult Khoa(int id, YeuCauKhoaNguoiDungDTO yeuCau) =>
        TraVe(nguoiDungBLL.Khoa(id, yeuCau));

    [HttpPut("{id:int}/reset-password")]
    public IActionResult DatLaiMatKhau(int id, YeuCauDatLaiMatKhauDTO yeuCau) =>
        TraVe(nguoiDungBLL.DatLaiMatKhau(id, yeuCau));
}
