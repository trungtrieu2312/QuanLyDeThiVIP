using System.ComponentModel.DataAnnotations;

using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class YeuCauTaoNguoiDungDTO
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
