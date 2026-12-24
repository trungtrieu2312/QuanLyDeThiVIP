using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class LichSuDeThiDTO
{
    public int? PhienBan { get; set; }
    public int? BanPdf { get; set; }
    public long Id { get; set; }
    [JsonPropertyName("examId")]
    public int MaDeThi { get; set; }
    [JsonPropertyName("action")]
    public string HanhDong { get; set; } = null!;
    [JsonPropertyName("fromStatus")]
    public string? TrangThaiCu { get; set; }
    [JsonPropertyName("toStatus")]
    public string TrangThaiMoi { get; set; } = null!;
    [JsonPropertyName("performedBy")]
    public int NguoiThucHien { get; set; }
    [JsonPropertyName("comment")]
    public string? NhanXet { get; set; }
    [JsonPropertyName("createdAt")]
    public DateTime LucTao { get; set; }

    [JsonPropertyName("performerName")]
    public string? TenNguoiThucHien { get; set; }   // lấy từ bảng người dùng
}
