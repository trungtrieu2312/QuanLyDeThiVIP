using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;

namespace QuanLyDeThiAPI.Controllers;

[ApiController]
[Route("api/departments")]
[Authorize]   // mọi người đã đăng nhập được xem; thêm/sửa chỉ Admin (đặt riêng từng hàm)
public class BoMonController : ControllerBase
{
    private readonly KhoaRepository _khoa;
    private readonly BoMonRepository _boMon;
    private readonly NguoiDungRepository _nguoiDung;

    public BoMonController(KhoaRepository khoa, BoMonRepository danhSachBoMon, NguoiDungRepository danhSachNguoiDung)
    {
        _khoa = khoa;
        _boMon = danhSachBoMon;
        _nguoiDung = danhSachNguoiDung;
    }

    [HttpGet]
    public IActionResult LayTatCa([FromQuery(Name = "onlyActive")] bool chiHoatDong = false)
    {
        return Ok(_boMon.LayTatCa(chiHoatDong));
    }

    [HttpGet("{id:int}")]
    public IActionResult LayTheoId(int id)
    {
        var d = _boMon.LayTheoId(id);
        return d == null ? NotFound(new { message = "Không tìm thấy bộ môn" }) : Ok(d);
    }

    [HttpPost]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult Tao(YeuCauBoMon yeuCau)
    {
        if (!_khoa.LayTatCa().Any(k => k.Id == yeuCau.MaKhoa && k.HoatDong))
            return BadRequest(new { message = "Hãy chọn khoa đang hoạt động" });
        var ma = yeuCau.Ma.Trim().ToUpperInvariant();
        if (_boMon.MaDaTonTai(ma))
            return BadRequest(new { message = "Mã bộ môn đã tồn tại" });

        int id = _boMon.Them(ma, yeuCau.Ten.Trim(), yeuCau.MaKhoa);
        HttpContext.Items["MaDoiTuong"] = id;
        return CreatedAtAction(nameof(LayTheoId), new { id }, _boMon.LayTheoId(id));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult CapNhat(int id, YeuCauBoMon yeuCau)
    {
        if (!_boMon.TonTai(id)) return NotFound(new { message = "Không tìm thấy bộ môn" });

        if (!_khoa.LayTatCa().Any(k => k.Id == yeuCau.MaKhoa && k.HoatDong))
            return BadRequest(new { message = "Hãy chọn khoa đang hoạt động" });
        var ma = yeuCau.Ma.Trim().ToUpperInvariant();
        if (_boMon.MaDaTonTai(ma, id))
            return BadRequest(new { message = "Mã bộ môn đã tồn tại" });

        _boMon.Sua(id, ma, yeuCau.Ten.Trim(), yeuCau.MaKhoa);
        return Ok(_boMon.LayTheoId(id));
    }

    // PUT /api/departments/1/active   body: { "isActive": false }
    [HttpPut("{id:int}/active")]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult DatHoatDong(int id, YeuCauKichHoat yeuCau)
    {
        if (!_boMon.TonTai(id)) return NotFound(new { message = "Không tìm thấy bộ môn" });

        if (!yeuCau.DangHoatDong && _boMon.CoMonDangHoatDong(id))
            return BadRequest(new { message = "Bộ môn còn môn học đang hoạt động, hãy ẩn các môn học trước" });

        if (yeuCau.DangHoatDong && !_khoa.LayTatCa().Any(k => k.Id == _boMon.LayTheoId(id)?.MaKhoa && k.HoatDong))
            return BadRequest(new { message = "Khoa đã ngừng hoạt động" });
        _boMon.DatHoatDong(id, yeuCau.DangHoatDong);
        return Ok(new { message = yeuCau.DangHoatDong ? "Đã kích hoạt bộ môn" : "Đã ẩn bộ môn" });
    }

    // PUT /api/departments/1/head   body: { "userId": 3 }  (userId = null để bỏ gán)
    [HttpPut("{id:int}/head")]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult DatTruongBoMon(int id, YeuCauDatTruongBoMon yeuCau)
    {
        if (!_boMon.TonTai(id)) return NotFound(new { message = "Không tìm thấy bộ môn" });

        if (yeuCau.MaNguoiDung.HasValue)
        {
            var nguoiDung = _nguoiDung.LayTheoId(yeuCau.MaNguoiDung.Value);
            if (nguoiDung == null)
                return BadRequest(new { message = "Người dùng không tồn tại" });
            if (nguoiDung.TenVaiTro != VaiTroHeThong.TruongBoMon)
                return BadRequest(new { message = "Người được gán phải có vai trò Trưởng bộ môn" });
            if (nguoiDung.MaBoMon != id)
                return BadRequest(new { message = "Người này không thuộc bộ môn đang chọn" });
            if (nguoiDung.DaKhoa)
                return BadRequest(new { message = "Tài khoản này đang bị khóa" });
        }

        _boMon.DatTruongBoMon(id, yeuCau.MaNguoiDung);
        return Ok(_boMon.LayTheoId(id));
    }
}