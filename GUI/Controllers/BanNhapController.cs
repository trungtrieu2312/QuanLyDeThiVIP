using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController, Authorize(Roles = "GiaoVien"), Route("api/soan")]
public class BanNhapController(BanNhapBLL banNhapBLL) : ControllerBase
{
    [HttpGet("{id:int}/nhap")]
    public IActionResult Doc(int id) => Ok(banNhapBLL.Doc(id));
    [HttpPut("{id:int}/nhap")]
    public IActionResult Luu(int id, YeuCauLuuNhapDTO n) => Ok(banNhapBLL.Luu(id, n));
    [HttpGet("{id:int}/moc")]
    public IActionResult LichSu(int id, int? so = null) => Ok(banNhapBLL.LichSu(id, so));
}
