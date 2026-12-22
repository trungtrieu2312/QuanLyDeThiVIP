using System.ComponentModel.DataAnnotations;

namespace QuanLyDeThiAPI.DTOs;

public class YeuCauDangNhap
{
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!;
}

public class ThongTinNguoiDungDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string Role { get; set; } = null!;
    public int? DepartmentId { get; set; }
    public bool MustChangePassword { get; set; }
}

public class PhanHoiDangNhap
{
    public string Token { get; set; } = null!;
    public DateTime ExpiresAt { get; set; }
    public ThongTinNguoiDungDto User { get; set; } = null!;
}

public class YeuCauDoiMatKhau
{
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại")]
    public string CurrentPassword { get; set; } = null!;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
    [MinLength(6, ErrorMessage = "Mật khẩu mới tối thiểu 6 ký tự")]
    public string NewPassword { get; set; } = null!;
}