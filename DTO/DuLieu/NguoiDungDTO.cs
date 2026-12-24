using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class NguoiDungDTO
{
    public int Id { get; set; }
    [JsonPropertyName("fullName")]
    public string HoTen { get; set; } = null!;
    public string Email { get; set; } = null!;
    [JsonPropertyName("passwordHash")]
    public string MaBamMatKhau { get; set; } = null!;
    [JsonPropertyName("roleId")]
    public int MaVaiTro { get; set; }
    [JsonPropertyName("departmentId")]
    public int? MaBoMon { get; set; }     // Admin, Khảo thí không thuộc bộ môn nào
    [JsonPropertyName("isLocked")]
    public bool DaKhoa { get; set; }
    [JsonPropertyName("mustChangePassword")]
    public bool PhaiDoiMatKhau { get; set; }
    [JsonPropertyName("lastLoginAt")]
    public DateTime? LanDangNhapCuoi { get; set; } // Chưa đăng nhập lần nào thì NULL
    [JsonPropertyName("createdAt")]
    public DateTime LucTao { get; set; }
    [JsonPropertyName("updatedAt")]
    public DateTime LucCapNhat { get; set; }

    [JsonPropertyName("roleName")]
    public string? TenVaiTro { get; set; }
}
