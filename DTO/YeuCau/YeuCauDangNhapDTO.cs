using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class YeuCauDangNhapDTO
{
    public string Email { get; set; } = null!;
    [JsonPropertyName("password")]
    public string MatKhau { get; set; } = null!;
}
