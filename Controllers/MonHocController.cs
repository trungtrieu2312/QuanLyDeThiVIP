using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;

namespace QuanLyDeThiAPI.Controllers;

[ApiController]
[Route("api/subjects")]
[Authorize]
public class MonHocController : ControllerBase
{
    private readonly MonHocRepository _monHoc;
    private readonly BoMonRepository _boMon;

    public MonHocController(MonHocRepository cacMonHoc, BoMonRepository danhSachBoMon)
    {
        _monHoc = cacMonHoc;
        _boMon = danhSachBoMon;
    }

    // GET /api/subjects?departmentId=1&onlyActive=true&keyword=lap
    [HttpGet]
    public IActionResult LayTatCa([FromQuery(Name = "departmentId")] int? maBoMon, [FromQuery(Name = "onlyActive")] bool chiHoatDong = false, [FromQuery(Name = "keyword")] string? tuKhoa = null)
    {
        return Ok(_monHoc.LayTatCa(maBoMon, chiHoatDong, tuKhoa));
    }

    [HttpGet("{id:int}")]
    public IActionResult LayTheoId(int id)
    {
        var s = _monHoc.LayTheoId(id);
        return s == null ? NotFound(new { message = "Không tìm thấy môn học" }) : Ok(s);
    }

    [HttpPost]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult Tao(YeuCauMonHoc yeuCau)
    {
        var ma = yeuCau.Ma.Trim().ToUpperInvariant();
        if (_monHoc.MaDaTonTai(ma))
            return BadRequest(new { message = "Mã môn học đã tồn tại" });
        if (!_boMon.TonTai(yeuCau.MaBoMon!.Value))
            return BadRequest(new { message = "Bộ môn không tồn tại" });

        int id = _monHoc.Them(ma, yeuCau.Ten.Trim(), yeuCau.MaBoMon.Value);
        HttpContext.Items["MaDoiTuong"] = id;
        return CreatedAtAction(nameof(LayTheoId), new { id }, _monHoc.LayTheoId(id));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult CapNhat(int id, YeuCauMonHoc yeuCau)
    {
        if (_monHoc.LayTheoId(id) == null)
            return NotFound(new { message = "Không tìm thấy môn học" });

        var ma = yeuCau.Ma.Trim().ToUpperInvariant();
        if (_monHoc.MaDaTonTai(ma, id))
            return BadRequest(new { message = "Mã môn học đã tồn tại" });
        if (!_boMon.TonTai(yeuCau.MaBoMon!.Value))
            return BadRequest(new { message = "Bộ môn không tồn tại" });

        _monHoc.CapNhat(id, ma, yeuCau.Ten.Trim(), yeuCau.MaBoMon.Value);
        return Ok(_monHoc.LayTheoId(id));
    }

    [HttpPut("{id:int}/active")]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult DatHoatDong(int id, YeuCauKichHoat yeuCau)
    {
        if (_monHoc.LayTheoId(id) == null)
            return NotFound(new { message = "Không tìm thấy môn học" });

        _monHoc.DatHoatDong(id, yeuCau.DangHoatDong);
        return Ok(new { message = yeuCau.DangHoatDong ? "Đã kích hoạt môn học" : "Đã ẩn môn học" });
    }
}