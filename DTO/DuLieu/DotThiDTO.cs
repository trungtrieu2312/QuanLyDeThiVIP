using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class DotThiDTO
{
    public int Id { get; set; }
    [JsonPropertyName("name")]
    public string Ten { get; set; } = null!;
    [JsonPropertyName("academicYear")]
    public string NamHoc { get; set; } = null!;  // VD: 2026-2027
    [JsonPropertyName("semester")]
    public int HocKy { get; set; }                  // 1, 2 hoặc 3 (học kỳ hè)
    [JsonPropertyName("startDate")]
    public DateTime? NgayBatDau { get; set; }
    [JsonPropertyName("endDate")]
    public DateTime? NgayKetThuc { get; set; }
    [JsonPropertyName("isClosed")]
    public bool DaDong { get; set; }
    [JsonPropertyName("createdAt")]
    public DateTime LucTao { get; set; }
}
