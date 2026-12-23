using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySql.Data.MySqlClient;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Services;
using System.ComponentModel.DataAnnotations;

namespace QuanLyDeThiAPI.Controllers;

public class YeuCauKhoa
{
    [Required, StringLength(20)] public string Ma { get; set; } = "";
    [Required, StringLength(150)] public string Ten { get; set; } = "";
}

[ApiController, Route("api/khoa"), Authorize(Roles = VaiTroHeThong.QuanTriVien)]
public class KhoaController(KhoaRepository khoa, GhiNhatKy nhatKy) : ControllerBase
{
    [HttpGet]
    public IActionResult DanhSach() => Ok(khoa.LayTatCa());

    [HttpPost]
    public IActionResult Them(YeuCauKhoa duLieu) => Luu(null, duLieu);

    [HttpPut("{id:int}")]
    public IActionResult Sua(int id, YeuCauKhoa duLieu) => Luu(id, duLieu);

    private IActionResult Luu(int? id, YeuCauKhoa duLieu)
    {
        try
        {
            if (!khoa.Luu(id, duLieu.Ma.Trim().ToUpperInvariant(), duLieu.Ten.Trim())) return NotFound();
            nhatKy.Ghi("LuuKhoa", "Khoa", id, duLieu.Ma);
            return Ok(new { message = "Đã lưu khoa" });
        }
        catch (MySqlException loi) when (loi.Number == 1062)
        {
            return Conflict(new { message = "Mã khoa đã tồn tại" });
        }
    }

    [HttpPut("{id:int}/hoat-dong")]
    public IActionResult DatHoatDong(int id, [FromBody] bool bat)
    {
        if (!khoa.DatHoatDong(id, bat))
            return Conflict(new { message = "Hãy chuyển hoặc ẩn các bộ môn đang hoạt động trước khi ẩn khoa." });
        nhatKy.Ghi("TrangThaiKhoa", "Khoa", id, bat ? "Kích hoạt" : "Ẩn khoa");
        return Ok(new { message = "Đã cập nhật trạng thái khoa" });
    }
}
