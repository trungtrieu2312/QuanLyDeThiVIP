using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Services;
using System.Text.Json;

namespace QuanLyDeThiAPI.Controllers;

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
