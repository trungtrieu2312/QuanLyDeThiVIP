using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

// Một dòng trong "lịch sử xử lý" của Trưởng bộ môn

public class BanGhiDuyetDTO
{
    public long Id { get; set; }
    [JsonPropertyName("examId")]
    public int MaDeThi { get; set; }
    [JsonPropertyName("examCode")]
    public string MaDe { get; set; } = null!;
    [JsonPropertyName("examTitle")]
    public string TieuDeThi { get; set; } = null!;
    [JsonPropertyName("subjectName")]
    public string TenMonHoc { get; set; } = null!;
    [JsonPropertyName("action")]
    public string HanhDong { get; set; } = null!;      // Approve | Reject
    [JsonPropertyName("result")]
    public string KetQua { get; set; } = null!;      // Approved | NeedsRevision
    [JsonPropertyName("comment")]
    public string? NhanXet { get; set; }
    [JsonPropertyName("performerName")]
    public string TenNguoiThucHien { get; set; } = null!;
    [JsonPropertyName("createdAt")]
    public DateTime LucTao { get; set; }
}
