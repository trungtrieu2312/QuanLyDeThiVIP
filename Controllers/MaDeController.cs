using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Services;
using System.Text.Json;

namespace QuanLyDeThiAPI.Controllers;

[ServiceFilter(typeof(PhanQuyenService)), ApiController, Authorize(Roles = "GiaoVien,TruongBoMon,KhaoThi"), Route("api/ma-de/{id:int}")]
public class MaDeController(MaDeService service) : ControllerBase
{
    [HttpGet]
    public IActionResult Doc(int id, int? ma = null) => Ok(service.Doc(id, ma));
    [HttpGet("dap-an"), Authorize(Roles = "GiaoVien,TruongBoMon")]
    public IActionResult DapAn(int id) => File(service.DapAn(id), TepCauHoiService.Excel, "Dap-an.xlsx");
    [HttpPost, Authorize(Roles = "GiaoVien")]
    public IActionResult Tao(int id, Tron t) { service.Tao(id, t); return Ok(); }
}
