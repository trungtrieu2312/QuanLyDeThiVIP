using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Services;

namespace QuanLyDeThiAPI.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = VaiTroHeThong.Admin)]   // cả controller chỉ Admin được vào
public class NguoiDungController : ControllerBase
{
    private readonly NguoiDungDAL _users;
    private readonly BoMonDAL _depts;
    private readonly GhiNhatKy _log;

    public NguoiDungController(NguoiDungDAL users, BoMonDAL depts, GhiNhatKy log)
    {
        _users = users;
        _depts = depts;
        _log = log;
    }

    private int MaNguoiDungHienTai => int.Parse(User.FindFirst("sub")!.Value);

    // GET /api/users?keyword=an&role=GiaoVien&departmentId=1
    [HttpGet]
    public IActionResult GetAll([FromQuery] string? keyword, [FromQuery] string? role, [FromQuery] int? departmentId)
    {
        var list = _users.Search(keyword, role, departmentId).Select(ToDto);
        return Ok(list);
    }

    // GET /api/users/roles  (để đổ vào dropdown chọn vai trò)
    [HttpGet("roles")]
    public IActionResult GetRoles()
    {
        return Ok(_users.LayDanhSachVaiTro());
    }

    [HttpGet("{id:int}")]
    public IActionResult GetById(int id)
    {
        var user = _users.LayTheoId(id);
        if (user == null) return NotFound(new { message = "Không tìm thấy người dùng" });
        return Ok(ToDto(user));
    }

    [HttpPost]
    public IActionResult Create(YeuCauTaoNguoiDung req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        if (_users.EmailDaTonTai(email))
            return BadRequest(new { message = "Email đã được sử dụng" });

        var error = CheckRoleAndDepartment(req.Role, req.DepartmentId, out var departmentId);
        if (error != null) return BadRequest(new { message = error });

        var hash = BCrypt.Net.BCrypt.HashPassword(req.Password);
        int id = _users.Them(req.FullName.Trim(), email, hash, req.Role, departmentId);

        _log.Log("CreateUser", "User", id, $"Tạo tài khoản {email} (vai trò {req.Role})");

        return CreatedAtAction(nameof(GetById), new { id }, ToDto(_users.LayTheoId(id)!));
    }

    [HttpPut("{id:int}")]
    public IActionResult Update(int id, YeuCauSuaNguoiDung req)
    {
        var user = _users.LayTheoId(id);
        if (user == null) return NotFound(new { message = "Không tìm thấy người dùng" });

        if (id == MaNguoiDungHienTai && req.Role != VaiTroHeThong.Admin)
            return BadRequest(new { message = "Không thể tự bỏ quyền Admin của chính mình" });

        var error = CheckRoleAndDepartment(req.Role, req.DepartmentId, out var departmentId);
        if (error != null) return BadRequest(new { message = error });

        _users.Sua(id, req.FullName.Trim(), req.Role, departmentId);

        _log.Log("UpdateUser", "User", id, $"Sửa tài khoản {user.Email}, vai trò mới {req.Role}");

        return Ok(ToDto(_users.LayTheoId(id)!));
    }

    // PUT /api/users/5/lock   body: { "isLocked": true }
    [HttpPut("{id:int}/lock")]
    public IActionResult Lock(int id, YeuCauKhoaNguoiDung req)
    {
        if (_users.LayTheoId(id) == null) return NotFound(new { message = "Không tìm thấy người dùng" });

        if (id == MaNguoiDungHienTai)
            return BadRequest(new { message = "Không thể tự khóa tài khoản của chính mình" });

        _users.SetLocked(id, req.IsLocked);

        _log.Log(req.IsLocked ? "LockUser" : "UnlockUser", "User", id, $"{(req.IsLocked ? "Khóa" : "Mở khóa")} tài khoản");
        
        return Ok(new { message = req.IsLocked ? "Đã khóa tài khoản" : "Đã mở khóa tài khoản" });
    }

    // PUT /api/users/5/reset-password   body: { "newPassword": "..." }
    [HttpPut("{id:int}/reset-password")]
    public IActionResult ResetPassword(int id, YeuCauDatLaiMatKhau req)
    {
        if (_users.LayTheoId(id) == null) return NotFound(new { message = "Không tìm thấy người dùng" });

        // must_change_password = true: người dùng phải đổi mật khẩu ở lần đăng nhập sau
        _users.DatMatKhau(id, BCrypt.Net.BCrypt.HashPassword(req.NewPassword), true);

        _log.Log("ResetPassword", "User", id, "Đặt lại mật khẩu");

        return Ok(new { message = "Đã đặt lại mật khẩu" });
    }

    // Kiểm tra vai trò hợp lệ và bộ môn phù hợp với vai trò
    private string? CheckRoleAndDepartment(string role, int? departmentId, out int? finalDepartmentId)
    {
        finalDepartmentId = null;

        if (!_users.LayDanhSachVaiTro().Any(r => r.Name == role))
            return "Vai trò không hợp lệ";

        // Chỉ Giáo viên và Trưởng bộ môn thuộc một bộ môn
        if (role != VaiTroHeThong.GiaoVien && role != VaiTroHeThong.TruongBoMon)
            return null;

        if (departmentId == null)
            return "Giáo viên và Trưởng bộ môn phải thuộc một bộ môn";
        if (!_depts.TonTai(departmentId.Value))
            return "Bộ môn không tồn tại";

        finalDepartmentId = departmentId;
        return null;
    }

    private static DanhSachNguoiDungDto ToDto(NguoiDung u) => new()
    {
        Id = u.Id,
        FullName = u.FullName,
        Email = u.Email,
        Role = u.RoleName!,
        DepartmentId = u.DepartmentId,
        IsLocked = u.IsLocked,
        MustChangePassword = u.MustChangePassword,
        LastLoginAt = u.LastLoginAt,
        CreatedAt = u.CreatedAt
    };
}