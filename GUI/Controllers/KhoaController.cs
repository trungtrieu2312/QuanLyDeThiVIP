using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController, Route("api/khoa"), Authorize(Roles = VaiTroHeThong.QuanTriVien)]
public class KhoaController(KhoaService service) : ApiCoSo
{
    [HttpGet]
    public IActionResult DanhSach() =>
        TraVe(service.DanhSach());

    [HttpPost]
    public IActionResult Them(YeuCauKhoa duLieu) =>
        TraVe(service.Them(duLieu));

    [HttpPut("{id:int}")]
    public IActionResult Sua(int id, YeuCauKhoa duLieu) =>
        TraVe(service.Sua(id, duLieu));

    [HttpPut("{id:int}/hoat-dong")]
    public IActionResult DatHoatDong(int id, [FromBody] bool bat) =>
        TraVe(service.DatHoatDong(id, bat));
}
