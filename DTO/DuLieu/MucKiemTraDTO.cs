using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

// Một mục trong bảng kiểm tra tính hợp lệ

public record MucKiemTraDTO(
    [property: JsonPropertyName("name")] string Ten,
    [property: JsonPropertyName("passed")] bool Dat,
    [property: JsonPropertyName("message")] string ThongBao);
