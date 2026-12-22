using System.ComponentModel.DataAnnotations;

namespace QuanLyDeThiAPI.DTOs;

public class YeuCauTaoNguoiDung
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên")]
    public string FullName { get; set; } = null!;

    [Required(ErrorMessage = "Vui lòng nhập email")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    public string Email { get; set; } = null!;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
    [MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
    public string Password { get; set; } = null!;

    [Required(ErrorMessage = "Vui lòng chọn vai trò")]
    public string Role { get; set; } = null!;

    public int? DepartmentId { get; set; }
}

public class YeuCauSuaNguoiDung
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên")]
    public string FullName { get; set; } = null!;

    [Required(ErrorMessage = "Vui lòng chọn vai trò")]
    public string Role { get; set; } = null!;

    public int? DepartmentId { get; set; }
}

public class YeuCauKhoaNguoiDung
{
    public bool IsLocked { get; set; }
}

public class YeuCauDatLaiMatKhau
{
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
    [MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
    public string NewPassword { get; set; } = null!;
}

public class DanhSachNguoiDungDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string Role { get; set; } = null!;
    public int? DepartmentId { get; set; }
    public bool IsLocked { get; set; }
    public bool MustChangePassword { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; }
}