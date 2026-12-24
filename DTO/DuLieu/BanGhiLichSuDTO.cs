using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

// Kết quả phân trang

public class BanGhiLichSuDTO
{
    public int? PhienBan { get; set; }
    public int? BanPdf { get; set; }
    public long Id { get; set; }
    [JsonPropertyName("examId")]
    public int MaDeThi { get; set; }
    [JsonPropertyName("examCode")]
    public string MaDe { get; set; } = null!;
    [JsonPropertyName("examTitle")]
    public string TieuDeThi { get; set; } = null!;
    [JsonPropertyName("action")]
    public string HanhDong { get; set; } = null!;
    [JsonPropertyName("fromStatus")]
    public string? TrangThaiCu { get; set; }
    [JsonPropertyName("toStatus")]
    public string TrangThaiMoi { get; set; } = null!;
    [JsonPropertyName("performerName")]
    public string TenNguoiThucHien { get; set; } = null!;
    [JsonPropertyName("comment")]
    public string? NhanXet { get; set; }
    [JsonPropertyName("createdAt")]
    public DateTime LucTao { get; set; }
}

// Một dòng nhật ký hoạt động
