using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController, ServiceFilter(typeof(BoLocPhanQuyen)), Authorize(Roles = "GiaoVien,TruongBoMon"), Route("api/kho")]
public class NganHangController(NganHangCauHoiBLL nganHangCauHoiBLL, MaTranBLL maTranBLL) : ControllerBase
{
    [HttpGet("mon-hoc")]
    public IActionResult MonHoc() => Ok(nganHangCauHoiBLL.MonHoc());

    [HttpGet("{mon:int}")]
    public IActionResult DanhSach(int mon, [FromQuery] LocCauHoiDTO loc) => Ok(nganHangCauHoiBLL.Trang(mon, loc));
    [HttpPost("{mon:int}/chuong"), Authorize(Roles = "TruongBoMon")]
    public IActionResult ThemChuong(int mon, [FromBody] string ten) { nganHangCauHoiBLL.ThemChuong(mon, ten); return Ok(); }
    [HttpPut("{mon:int}/chuong/{id:int}"), Authorize(Roles = "TruongBoMon")]
    public IActionResult DoiTen(int mon, int id, [FromBody] string ten) { nganHangCauHoiBLL.DoiTen(mon, id, ten); return Ok(); }

    [HttpPost("{mon:int}/chon")]
    public IActionResult Chon(int mon, int[] ids) => Ok(nganHangCauHoiBLL.Chon(mon, ids));
    [HttpPost("{mon:int}/trung"), Authorize(Roles = "GiaoVien")]
    public IActionResult Trung(int mon, string[] ds) => Ok(nganHangCauHoiBLL.Trung(mon, ds));
    [HttpPost("{mon:int}/cau"), Authorize(Roles = "GiaoVien")]
    public IActionResult Luu(int mon, List<DongCauHoiDTO> ds) { nganHangCauHoiBLL.Luu(mon, ds); return Ok(new { so = ds.Count }); }
    [HttpPut("{mon:int}/cau/{id:int}")]
    public IActionResult Duyet(int mon, int id, string den, int lan) { nganHangCauHoiBLL.Duyet(mon, id, den, lan); return Ok(); }
    [HttpPost("{mon:int}/ma-tran"), Authorize(Roles = "GiaoVien")]
    public IActionResult Tao(int mon, YeuCauMaTranDTO m) => Ok(maTranBLL.Tao(mon, m));
    [HttpPost("{mon:int}/ma-tran-chuan"), Authorize(Roles = "TruongBoMon")]
    public IActionResult LuuChuan(int mon, YeuCauMaTranDTO m) => Ok(new { id = maTranBLL.LuuChuan(mon, m) });

    [HttpGet("mau"), HttpGet("{mon:int}/mau"), Authorize(Roles = "GiaoVien")]
    public IActionResult Mau(int? mon, bool word = false)
    {
        var chuong = mon.HasValue ? nganHangCauHoiBLL.Chuong(mon.Value) : Array.Empty<string>();
        return File(TepCauHoiBLL.Tao(word, chuong, mon.HasValue), word ? "application/vnd.openxmlformats-officedocument.wordprocessingml.document" : TepCauHoiBLL.Excel, word ? "mau.docx" : "mau.xlsx");
    }

    [HttpPost("doc"), Authorize(Roles = "GiaoVien"), RequestSizeLimit(9000000)]
    public IActionResult Doc(IFormFile file, [FromQuery] bool nganHang = false)
    {
        try { return Ok(TepCauHoiBLL.Doc(new TepNhapDTO(file.FileName, file.Length, file.OpenReadStream), nganHang)); }
        catch (InvalidDataException e) { return BadRequest(new { message = e.Message }); }
        catch (Exception) { return BadRequest(new { message = "Không đọc được tài liệu. Kiểm tra định dạng và mẫu." }); }
    }
}
