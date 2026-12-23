using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Services;
using System.Text.Json;

namespace QuanLyDeThiAPI.Controllers;

[ApiController, ServiceFilter(typeof(PhanQuyenService)), Authorize(Roles = "GiaoVien,TruongBoMon"), Route("api/kho")]
public class NganHangController(NganHangService service, MaTranService maTran) : ControllerBase
{
    [HttpGet("{mon:int}")]
    public IActionResult DanhSach(int mon, [FromQuery] LocCauHoi loc) => Ok(service.Trang(mon, loc));
    [HttpPost("{mon:int}/chuong"), Authorize(Roles = "TruongBoMon")]
    public IActionResult ThemChuong(int mon, [FromBody] string ten) { service.ThemChuong(mon, ten); return Ok(); }
    [HttpPut("{mon:int}/chuong/{id:int}"), Authorize(Roles = "TruongBoMon")]
    public IActionResult DoiTen(int mon, int id, [FromBody] string ten) { service.DoiTen(mon, id, ten); return Ok(); }

    [HttpPost("{mon:int}/chon")]
    public IActionResult Chon(int mon, int[] ids) => Ok(service.Chon(mon, ids));
    [HttpPost("{mon:int}/trung"), Authorize(Roles = "GiaoVien")]
    public IActionResult Trung(int mon, string[] ds) => Ok(service.Trung(mon, ds));
    [HttpPost("{mon:int}/cau"), Authorize(Roles = "GiaoVien")]
    public IActionResult Luu(int mon, List<Dong> ds) { service.Luu(mon, ds); return Ok(new { so = ds.Count }); }
    [HttpPut("{mon:int}/cau/{id:int}")]
    public IActionResult Duyet(int mon, int id, string den, int lan) { service.Duyet(mon, id, den, lan); return Ok(); }
    [HttpPost("{mon:int}/ma-tran"), Authorize(Roles = "GiaoVien")]
    public IActionResult Tao(int mon, MaTran m) => Ok(maTran.Tao(mon, m));
    [HttpPost("{mon:int}/ma-tran-chuan"), Authorize(Roles = "TruongBoMon")]
    public IActionResult LuuChuan(int mon, MaTran m) => Ok(new { id = maTran.LuuChuan(mon, m) });

    [HttpGet("{mon:int}/mau"), Authorize(Roles = "GiaoVien")]
    public IActionResult Mau(int mon, bool word = false)
    {
        var chuong = service.Chuong(mon);
        return File(TepCauHoiService.Tao(word, chuong), word ? "application/vnd.openxmlformats-officedocument.wordprocessingml.document" : TepCauHoiService.Excel, word ? "mau.docx" : "mau.xlsx");
    }

    [HttpPost("doc"), Authorize(Roles = "GiaoVien"), RequestSizeLimit(9000000)]
    public IActionResult Doc(IFormFile file)
    {
        try { return Ok(TepCauHoiService.Doc(file)); }
        catch (InvalidDataException e) { return BadRequest(new { message = e.Message }); }
        catch (Exception) { return BadRequest(new { message = "Không đọc được tài liệu. Kiểm tra định dạng và mẫu." }); }
    }
}
