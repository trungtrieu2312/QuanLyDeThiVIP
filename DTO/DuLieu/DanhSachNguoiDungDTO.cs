using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class DanhSachNguoiDungDTO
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
