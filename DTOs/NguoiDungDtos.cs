using System.ComponentModel.DataAnnotations;

using System.Text.Json.Serialization;

namespace QuanLyDeThiAPI.DTOs;

public class YeuCauTaoNguoiDung
{
    [JsonPropertyName("fullName")]
    [Required(ErrorMessage = "Vui lòng nhập họ tên")]
    public string HoTen { get; set; } = null!;

    [Required(ErrorMessage = "Vui lòng nhập email")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    public string Email { get; set; } = null!;

    [JsonPropertyName("password")]
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
    [MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
    public string MatKhau { get; set; } = null!;

    [JsonPropertyName("role")]
    [Required(ErrorMessage = "Vui lòng chọn vai trò")]
    public string VaiTro { get; set; } = null!;

    [JsonPropertyName("departmentId")]
    public int? MaBoMon { get; set; }
}

public class YeuCauSuaNguoiDung
{
    [JsonPropertyName("fullName")]
    [Required(ErrorMessage = "Vui lòng nhập họ tên")]
    public string HoTen { get; set; } = null!;

    [JsonPropertyName("role")]
    [Required(ErrorMessage = "Vui lòng chọn vai trò")]
    public string VaiTro { get; set; } = null!;

    [JsonPropertyName("departmentId")]
    public int? MaBoMon { get; set; }
}

public class YeuCauKhoaNguoiDung
{
    [JsonPropertyName("isLocked")]
    public bool DaKhoa { get; set; }
}

public class YeuCauDatLaiMatKhau
{
    [JsonPropertyName("newPassword")]
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
    [MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
    public string MatKhauMoi { get; set; } = null!;
}

public class DanhSachNguoiDungDto
{
    public int Id { get; set; }
    [JsonPropertyName("fullName")]
    public string HoTen { get; set; } = null!;
    public string Email { get; set; } = null!;
    [JsonPropertyName("role")]
    public string VaiTro { get; set; } = null!;
    [JsonPropertyName("departmentId")]
    public int? MaBoMon { get; set; }
    [JsonPropertyName("isLocked")]
    public bool DaKhoa { get; set; }
    [JsonPropertyName("mustChangePassword")]
    public bool PhaiDoiMatKhau { get; set; }
    [JsonPropertyName("lastLoginAt")]
    public DateTime? LanDangNhapCuoi { get; set; }
    [JsonPropertyName("createdAt")]
    public DateTime LucTao { get; set; }
}