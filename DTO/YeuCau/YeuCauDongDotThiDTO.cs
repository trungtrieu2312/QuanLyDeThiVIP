using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class YeuCauDongDotThiDTO
{
    [JsonPropertyName("isClosed")]
    public bool DaDong { get; set; }
}
