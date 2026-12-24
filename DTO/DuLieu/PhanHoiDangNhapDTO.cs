using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class PhanHoiDangNhapDTO
{
    public string Token { get; set; } = null!;
    [JsonPropertyName("expiresAt")]
    public DateTime LucHetHan { get; set; }
    [JsonPropertyName("user")]
    public ThongTinNguoiDungDTO NguoiDung { get; set; } = null!;
}
