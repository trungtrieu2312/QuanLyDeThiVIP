using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class YeuCauKichHoatDTO
{
    [JsonPropertyName("isActive")]
    public bool DangHoatDong { get; set; }
}
