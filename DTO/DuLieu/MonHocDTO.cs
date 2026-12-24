using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class MonHocDTO
{
    public int Id { get; set; }
    [JsonPropertyName("code")]
    public string Ma { get; set; } = null!;
    [JsonPropertyName("name")]
    public string Ten { get; set; } = null!;
    [JsonPropertyName("departmentId")]
    public int MaBoMon { get; set; }
    [JsonPropertyName("isActive")]
    public bool DangHoatDong { get; set; } = true;
    [JsonPropertyName("createdAt")]
    public DateTime LucTao { get; set; }

    [JsonPropertyName("departmentName")]
    public string? TenBoMon { get; set; }
}
