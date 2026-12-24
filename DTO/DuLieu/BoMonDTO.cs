using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class BoMonDTO
{
    public int MaKhoa { get; set; }
    public string TenKhoa { get; set; } = "";
    public int Id { get; set; }
    [JsonPropertyName("code")]
    public string Ma { get; set; } = null!;
    [JsonPropertyName("name")]
    public string Ten { get; set; } = null!;
    [JsonPropertyName("headUserId")]
    public int? MaTruongBoMon { get; set; }       // Trưởng bộ môn, có thể chưa gán
    [JsonPropertyName("isActive")]
    public bool DangHoatDong { get; set; } = true;
    [JsonPropertyName("createdAt")]
    public DateTime LucTao { get; set; }
    [JsonPropertyName("headUserName")]
    public string? TenTruongBoMon { get; set; }
}
