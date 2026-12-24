using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController, Authorize(Roles = "GiaoVien"), Route("api/soan")]
public class BanNhapController(BanNhapService service) : ControllerBase
{
    [HttpGet("{id:int}/nhap")]
    public IActionResult Doc(int id) => Ok(service.Doc(id));
    [HttpPut("{id:int}/nhap")]
    public IActionResult Luu(int id, Nhap n) => Ok(service.Luu(id, n));
    [HttpGet("{id:int}/moc")]
    public IActionResult LichSu(int id, int? so = null) => Ok(service.LichSu(id, so));
}
