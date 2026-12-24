using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class ThongTinNguoiDungDTO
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
