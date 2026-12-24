using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController, Route("api/khoa"), Authorize(Roles = VaiTroHeThong.QuanTriVien)]
public class KhoaController(KhoaBLL khoaBLL) : ApiCoSo
{
    [HttpGet]
    public IActionResult DanhSach() =>
        TraVe(khoaBLL.DanhSach());

    [HttpPost]
    public IActionResult Them(YeuCauKhoaDTO duLieu) =>
        TraVe(khoaBLL.Them(duLieu));

    [HttpPut("{id:int}")]
    public IActionResult Sua(int id, YeuCauKhoaDTO duLieu) =>
        TraVe(khoaBLL.Sua(id, duLieu));

    [HttpPut("{id:int}/hoat-dong")]
    public IActionResult DatHoatDong(int id, [FromBody] bool bat) =>
        TraVe(khoaBLL.DatHoatDong(id, bat));
}
