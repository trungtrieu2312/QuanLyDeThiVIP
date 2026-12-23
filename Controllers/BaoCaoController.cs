using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Services;
using System.Text.Json;

namespace QuanLyDeThiAPI.Controllers;

[ServiceFilter(typeof(PhanQuyenService)), ApiController, Authorize(Roles = "Admin,TruongBoMon,GiaoVien,KhaoThi"), Route("api/bao-cao")]
public class BaoCaoController(BaoCaoService service) : ControllerBase
{
    [HttpGet("loc")]
    public IActionResult Loc() => Ok(service.Loc());
    [HttpPost, Authorize(Roles = "Admin,TruongBoMon")]
    public IActionResult PhanCong(Giao g) { service.Giao(g); return Ok(); }
    [HttpGet]
    public IActionResult BaoCao(int mon = 0, int dot = 0, int gv = 0, bool excel = false, int bm = 0, int khoa = 0)
    {
        var data = service.Lay(mon, dot, gv, bm, khoa);
        return excel ? File(service.Excel(data), TepCauHoiService.Excel, "Bao-cao.xlsx") : Ok(data);
    }
}
