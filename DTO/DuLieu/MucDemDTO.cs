using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

// Kết quả phân trang

public record MucDemDTO(
    [property: JsonPropertyName("name")] string Ten,
    [property: JsonPropertyName("count")] int SoLuong);
