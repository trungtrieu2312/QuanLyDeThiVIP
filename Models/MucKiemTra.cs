using System.Text.Json.Serialization;

namespace QuanLyDeThiAPI.Models;

// Một mục trong bảng kiểm tra tính hợp lệ
public record MucKiemTra(
    [property: JsonPropertyName("name")] string Ten,
    [property: JsonPropertyName("passed")] bool Dat,
    [property: JsonPropertyName("message")] string ThongBao);