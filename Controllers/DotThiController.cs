using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;

namespace QuanLyDeThiAPI.Controllers;

[ApiController]
[Route("api/exam-periods")]
[Authorize]
public class DotThiController : ControllerBase
{
    private readonly DotThiRepository _dotThi;

    public DotThiController(DotThiRepository cacDotThi)
    {
        _dotThi = cacDotThi;
    }

    // GET /api/exam-periods?onlyOpen=true
    [HttpGet]
    public IActionResult LayTatCa([FromQuery(Name = "onlyOpen")] bool chiDangMo = false)
    {
        return Ok(_dotThi.LayTatCa(chiDangMo));
    }

    [HttpGet("{id:int}")]
    public IActionResult LayTheoId(int id)
    {
        var p = _dotThi.LayTheoId(id);
        return p == null ? NotFound(new { message = "Không tìm thấy đợt thi" }) : Ok(p);
    }

    [HttpPost]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult Tao(YeuCauDotThi yeuCau)
    {
        var loi = KiemTra(yeuCau);
        if (loi != null) return BadRequest(new { message = loi });

        int id = _dotThi.Them(yeuCau.Ten.Trim(), yeuCau.NamHoc.Trim(), yeuCau.HocKy, yeuCau.NgayBatDau, yeuCau.NgayKetThuc);
        HttpContext.Items["MaDoiTuong"] = id;
        return CreatedAtAction(nameof(LayTheoId), new { id }, _dotThi.LayTheoId(id));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult CapNhat(int id, YeuCauDotThi yeuCau)
    {
        if (_dotThi.LayTheoId(id) == null)
            return NotFound(new { message = "Không tìm thấy đợt thi" });

        var loi = KiemTra(yeuCau);
        if (loi != null) return BadRequest(new { message = loi });

        _dotThi.CapNhat(id, yeuCau.Ten.Trim(), yeuCau.NamHoc.Trim(), yeuCau.HocKy, yeuCau.NgayBatDau, yeuCau.NgayKetThuc);
        return Ok(_dotThi.LayTheoId(id));
    }

    // PUT /api/exam-periods/1/close   body: { "isClosed": true }
    [HttpPut("{id:int}/close")]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult Dong(int id, YeuCauDongDotThi yeuCau)
    {
        if (_dotThi.LayTheoId(id) == null)
            return NotFound(new { message = "Không tìm thấy đợt thi" });

        _dotThi.DatTrangThaiDong(id, yeuCau.DaDong);
        return Ok(new { message = yeuCau.DaDong ? "Đã đóng đợt thi" : "Đã mở lại đợt thi" });
    }

    private static string? KiemTra(YeuCauDotThi yeuCau)
    {
        // Năm học dạng 2026-2027: hai năm liên tiếp
        var m = Regex.Match(yeuCau.NamHoc.Trim(), @"^(\d{4})-(\d{4})$");
        if (!m.Success || int.Parse(m.Groups[2].Value) != int.Parse(m.Groups[1].Value) + 1)
            return "Năm học phải có dạng 2026-2027 (hai năm liên tiếp)";

        if (yeuCau.NgayBatDau.HasValue && yeuCau.NgayKetThuc.HasValue && yeuCau.NgayKetThuc < yeuCau.NgayBatDau)
            return "Ngày kết thúc phải sau hoặc bằng ngày bắt đầu";

        return null;
    }
}