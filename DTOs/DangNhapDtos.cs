using System.ComponentModel.DataAnnotations;

using System.Text.Json.Serialization;

namespace QuanLyDeThiAPI.DTOs;

public class YeuCauDangNhap
{
    public string Email { get; set; } = null!;
    [JsonPropertyName("password")]
    public string MatKhau { get; set; } = null!;
}

public class ThongTinNguoiDungDto
{
    public int Id { get; set; }
    [JsonPropertyName("fullName")]
    public string HoTen { get; set; } = null!;
    public string Email { get; set; } = null!;
    [JsonPropertyName("role")]
    public string VaiTro { get; set; } = null!;
    [JsonPropertyName("departmentId")]
    public int? MaBoMon { get; set; }
    [JsonPropertyName("mustChangePassword")]
    public bool PhaiDoiMatKhau { get; set; }
}

public class PhanHoiDangNhap
{
    public string Token { get; set; } = null!;
    [JsonPropertyName("expiresAt")]
    public DateTime LucHetHan { get; set; }
    [JsonPropertyName("user")]
    public ThongTinNguoiDungDto NguoiDung { get; set; } = null!;
}

public class YeuCauDoiMatKhau
{
    [JsonPropertyName("currentPassword")]
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại")]
    public string MatKhauHienTai { get; set; } = null!;

    [JsonPropertyName("newPassword")]
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
    [MinLength(6, ErrorMessage = "Mật khẩu mới tối thiểu 6 ký tự")]
    public string MatKhauMoi { get; set; } = null!;
}