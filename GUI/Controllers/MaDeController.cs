using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ServiceFilter(typeof(BoLocPhanQuyen)), ApiController, Authorize(Roles = "GiaoVien,TruongBoMon,KhaoThi"), Route("api/ma-de/{id:int}")]
public class MaDeController(TronDeBLL tronDeBLL) : ControllerBase
{
    [HttpGet]
    public IActionResult Doc(int id, int? ma = null) => Ok(tronDeBLL.Doc(id, ma));
    [HttpGet("dap-an"), Authorize(Roles = "GiaoVien,TruongBoMon")]
    public IActionResult DapAn(int id) => File(tronDeBLL.DapAn(id), TepCauHoiBLL.Excel, "Dap-an.xlsx");
    [HttpPost, Authorize(Roles = "GiaoVien")]
    public IActionResult Tao(int id, YeuCauTronDeDTO t) { tronDeBLL.Tao(id, t); return Ok(); }
}
