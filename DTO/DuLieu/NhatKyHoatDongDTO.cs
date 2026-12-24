using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

// Kết quả phân trang

public class NhatKyHoatDongDTO
{
    public string? MaPhien { get; set; }
    public string? ThietBi { get; set; }
    public int? KetQua { get; set; }
    public long Id { get; set; }
    [JsonPropertyName("userId")]
    public int? MaNguoiDung { get; set; }
    [JsonPropertyName("userName")]
    public string? TenNguoiDung { get; set; }   // lấy từ bảng người dùng
    [JsonPropertyName("action")]
    public string HanhDong { get; set; } = null!;
    [JsonPropertyName("entityType")]
    public string? LoaiDoiTuong { get; set; }
    [JsonPropertyName("entityId")]
    public int? MaDoiTuong { get; set; }
    [JsonPropertyName("detail")]
    public string? ChiTiet { get; set; }
    [JsonPropertyName("ipAddress")]
    public string? DiaChiIp { get; set; }
    [JsonPropertyName("createdAt")]
    public DateTime LucTao { get; set; }
}

// Thống kê
