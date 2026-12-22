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
    private readonly NguoiDungDAL _users;
    private readonly DichVuToken _dichVuToken;
    private readonly GhiNhatKy _log;

    public XacThucController(NguoiDungDAL users, DichVuToken dichVuToken, GhiNhatKy log)
    {
        _users = users;
        _dichVuToken = dichVuToken;
        _log = log;
    }

    private int MaNguoiDungHienTai => int.Parse(User.FindFirst("sub")!.Value);

    [HttpPost("login")]
    [AllowAnonymous]
    public IActionResult Login(YeuCauDangNhap req)
    {
        var user = _users.LayTheoEmail(req.Email.Trim());

        // Sai email hoặc sai mật khẩu đều trả cùng một thông báo, để không lộ email nào tồn tại
        if (user == null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
        {
            _log.Log("LoginFailed", "User", user?.Id, $"Đăng nhập thất bại: {req.Email}", user?.Id);
            return Unauthorized(new { message = "Email hoặc mật khẩu không đúng" });
        }

        if (user.IsLocked)
        {
            _log.Log("LoginBlocked", "User", user.Id, "Tài khoản bị khóa", user.Id);
            return StatusCode(403, new { message = "Tài khoản đã bị khóa, vui lòng liên hệ quản trị viên" });
        }

        _users.CapNhatLanDangNhapCuoi(user.Id);
        _log.Log("Login", "User", user.Id, "Đăng nhập thành công", user.Id);

        var (token, expiresAt) = _dichVuToken.TaoToken(user);

        return Ok(new PhanHoiDangNhap
        {
            Token = token,
            ExpiresAt = expiresAt,
            User = ToDto(user)
        });
    }

    // Kiểm tra token: trả về thông tin người đang đăng nhập
    [HttpGet("me")]
    [Authorize]
    public IActionResult Me()
    {
        var user = _users.LayTheoId(MaNguoiDungHienTai);
        if (user == null || user.IsLocked) return Unauthorized();
        return Ok(ToDto(user));
    }

    // Đổi mật khẩu (mọi vai trò). Sau khi đổi, cờ "phải đổi mật khẩu" được tắt.
    [HttpPut("change-password")]
    [Authorize]
    public IActionResult ChangePassword(YeuCauDoiMatKhau req)
    {
        var user = _users.LayTheoId(MaNguoiDungHienTai);
        if (user == null || user.IsLocked) return Unauthorized();

        if (!BCrypt.Net.BCrypt.Verify(req.CurrentPassword, user.PasswordHash))
            return BadRequest(new { message = "Mật khẩu hiện tại không đúng" });

        if (req.CurrentPassword == req.NewPassword)
            return BadRequest(new { message = "Mật khẩu mới phải khác mật khẩu hiện tại" });

        _users.DatMatKhau(user.Id, BCrypt.Net.BCrypt.HashPassword(req.NewPassword), false);
        _log.Log("ChangePassword", "User", user.Id, "Đổi mật khẩu");

        return Ok(new { message = "Đổi mật khẩu thành công" });
    }

    private static ThongTinNguoiDungDto ToDto(NguoiDung u) => new()
    {
        Id = u.Id,
        FullName = u.FullName,
        Email = u.Email,
        Role = u.RoleName!,
        DepartmentId = u.DepartmentId,
        MustChangePassword = u.MustChangePassword
    };
}