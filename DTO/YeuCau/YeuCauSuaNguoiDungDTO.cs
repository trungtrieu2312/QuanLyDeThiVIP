using System.ComponentModel.DataAnnotations;

using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class YeuCauSuaNguoiDungDTO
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
