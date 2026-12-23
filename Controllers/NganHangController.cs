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
    [HttpPost("{mon:int}/chuong")]
    public IActionResult ThemChuong(int mon, [FromBody] string ten) { service.ThemChuong(mon, ten); return Ok(); }
    [HttpPost("{mon:int}/chon")]
    public IActionResult Chon(int mon, int[] ids) => Ok(service.Chon(mon, ids));
    [HttpPost("{mon:int}/trung")]
    public IActionResult Trung(int mon, string[] ds) => Ok(service.Trung(mon, ds));
    [HttpPost("{mon:int}/cau")]
    public IActionResult Luu(int mon, List<Dong> ds) { service.Luu(mon, ds); return Ok(new { so = ds.Count }); }
    [HttpPut("{mon:int}/cau/{id:int}")]
    public IActionResult Duyet(int mon, int id, string den, int lan) { service.Duyet(mon, id, den, lan); return Ok(); }
    [HttpPost("{mon:int}/ma-tran")]
    public IActionResult Tao(int mon, MaTran m) => Ok(maTran.Tao(mon, m));
    [HttpGet("{mon:int}/mau")]
    public IActionResult Mau(int mon, bool word = false)
    {
        var chuong = service.Chuong(mon);
        return File(TepCauHoiService.Tao(word, chuong), word ? "application/vnd.openxmlformats-officedocument.wordprocessingml.document" : TepCauHoiService.Excel, word ? "mau.docx" : "mau.xlsx");
    }

    [HttpPost("doc"), RequestSizeLimit(9000000)]
    public IActionResult Doc(IFormFile file)
    {
        try { return Ok(TepCauHoiService.Doc(file)); }
        catch (InvalidDataException e) { return BadRequest(new { message = e.Message }); }
        catch (Exception) { return BadRequest(new { message = "Không đọc được tài liệu. Kiểm tra định dạng và mẫu." }); }
    }
}
