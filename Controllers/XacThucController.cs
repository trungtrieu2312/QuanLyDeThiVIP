using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Services;

namespace QuanLyDeThiAPI.Controllers;

[ApiController]
[Route("api/auth")]
public class XacThucController : ControllerBase
{
    private readonly NguoiDungRepository _nguoiDung;
    private readonly DichVuToken _dichVuToken;
    private readonly GhiNhatKy _ghiNhatKy;

    public XacThucController(NguoiDungRepository danhSachNguoiDung, DichVuToken dichVuToken, GhiNhatKy nhatKy)
    {
        _nguoiDung = danhSachNguoiDung;
        _dichVuToken = dichVuToken;
        _ghiNhatKy = nhatKy;
    }

    private int MaNguoiDungHienTai => int.Parse(User.FindFirst("sub")!.Value);

    [HttpPost("login")]
    [AllowAnonymous]
    public IActionResult DangNhap(YeuCauDangNhap yeuCau)
    {
        var nguoiDung = _nguoiDung.LayTheoEmail(yeuCau.Email.Trim());

        // Sai email hoặc sai mật khẩu đều trả cùng một thông báo, để không lộ email nào tồn tại
        if (nguoiDung == null || !BCrypt.Net.BCrypt.Verify(yeuCau.MatKhau, nguoiDung.MaBamMatKhau))
        {
            _ghiNhatKy.Ghi("LoginFailed", "User", nguoiDung?.Id, $"Đăng nhập thất bại: {yeuCau.Email}", nguoiDung?.Id, 401);
            return Unauthorized(new { message = "Email hoặc mật khẩu không đúng" });
        }

        if (nguoiDung.DaKhoa)
        {
            _ghiNhatKy.Ghi("LoginBlocked", "User", nguoiDung.Id, "Tài khoản bị khóa", nguoiDung.Id, 403);
            return StatusCode(403, new { message = "Tài khoản đã bị khóa, vui lòng liên hệ quản trị viên" });
        }

        _nguoiDung.CapNhatLanDangNhapCuoi(nguoiDung.Id);
        var phien = Guid.NewGuid().ToString("N");
        var (token, thoiDiemHetHan) = _dichVuToken.TaoToken(nguoiDung, phien);
        _ghiNhatKy.Ghi("Login", "User", nguoiDung.Id, "Đăng nhập thành công", nguoiDung.Id, phien: phien);

        return Ok(new PhanHoiDangNhap
        {
            Token = token,
            LucHetHan = thoiDiemHetHan,
            NguoiDung = ChuyenSangDto(nguoiDung)
        });
    }

    [HttpPost("logout"), Authorize]
    public IActionResult DangXuat()
    {
        _ghiNhatKy.Ghi("Logout", "User", MaNguoiDungHienTai, "Đăng xuất");
        return Ok();
    }

    // Trả về thông tin người đang đăng nhập.
    [HttpGet("me")]
    [Authorize]
    public IActionResult ThongTinCuaToi()
    {
        var nguoiDung = _nguoiDung.LayTheoId(MaNguoiDungHienTai);
        if (nguoiDung == null || nguoiDung.DaKhoa) return Unauthorized();
        return Ok(ChuyenSangDto(nguoiDung));
    }

    // Đổi mật khẩu (mọi vai trò). Sau khi đổi, cờ "phải đổi mật khẩu" được tắt.
    [HttpPut("change-password")]
    [Authorize]
    public IActionResult DoiMatKhau(YeuCauDoiMatKhau yeuCau)
    {
        var nguoiDung = _nguoiDung.LayTheoId(MaNguoiDungHienTai);
        if (nguoiDung == null || nguoiDung.DaKhoa) return Unauthorized();

        if (!BCrypt.Net.BCrypt.Verify(yeuCau.MatKhauHienTai, nguoiDung.MaBamMatKhau))
            return BadRequest(new { message = "Mật khẩu hiện tại không đúng" });

        if (yeuCau.MatKhauHienTai == yeuCau.MatKhauMoi)
            return BadRequest(new { message = "Mật khẩu mới phải khác mật khẩu hiện tại" });

        _nguoiDung.DatMatKhau(nguoiDung.Id, BCrypt.Net.BCrypt.HashPassword(yeuCau.MatKhauMoi), false);
        _ghiNhatKy.Ghi("ChangePassword", "User", nguoiDung.Id, "Đổi mật khẩu");

        return Ok(new { message = "Đổi mật khẩu thành công" });
    }

    private static ThongTinNguoiDungDto ChuyenSangDto(NguoiDung nguoiDung) => new()
    {
        Id = nguoiDung.Id,
        HoTen = nguoiDung.HoTen,
        Email = nguoiDung.Email,
        VaiTro = nguoiDung.TenVaiTro!,
        MaBoMon = nguoiDung.MaBoMon,
        PhaiDoiMatKhau = nguoiDung.PhaiDoiMatKhau
    };
}