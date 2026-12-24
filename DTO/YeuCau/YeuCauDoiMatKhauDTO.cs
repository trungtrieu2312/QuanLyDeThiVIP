using System.ComponentModel.DataAnnotations;

using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class YeuCauDoiMatKhauDTO
{
    [JsonPropertyName("currentPassword")]
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại")]
    public string MatKhauHienTai { get; set; } = null!;

    [JsonPropertyName("newPassword")]
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
    [MinLength(6, ErrorMessage = "Mật khẩu mới tối thiểu 6 ký tự")]
    public string MatKhauMoi { get; set; } = null!;
}
