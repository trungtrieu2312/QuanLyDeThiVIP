using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class DeThiDTO
{
    public int BanPdf { get; set; }
    public int? BanDuyet { get; set; }
    public string? NamHoc { get; set; }
    public int? HocKy { get; set; }
    public string TenBoMon { get; set; } = "";
    public string TenKhoa { get; set; } = "";
    public int MaKhoa { get; set; }
    public int PhienBan { get; set; }
    public int Id { get; set; }
    [JsonPropertyName("code")]
    public string Ma { get; set; } = null!;
    [JsonPropertyName("title")]
    public string TieuDe { get; set; } = null!;
    [JsonPropertyName("subjectId")]
    public int MaMonHoc { get; set; }
    [JsonPropertyName("examPeriodId")]
    public int? MaDotThi { get; set; }
    [JsonPropertyName("createdBy")]
    public int NguoiTao { get; set; }
    [JsonPropertyName("examType")]
    public string KieuDe { get; set; } = LoaiDeThi.KetHop;
    [JsonPropertyName("durationMinutes")]
    public int SoPhut { get; set; } = 60;
    [JsonPropertyName("totalScore")]
    public decimal TongDiem { get; set; } = 10m;
    [JsonPropertyName("notes")]
    public string? GhiChu { get; set; }
    [JsonPropertyName("status")]
    public string TrangThai { get; set; } = TrangThaiDeThi.Nhap;
    [JsonPropertyName("submittedAt")]
    public DateTime? LucGui { get; set; }
    [JsonPropertyName("approvedAt")]
    public DateTime? LucDuyet { get; set; }
    [JsonPropertyName("createdAt")]
    public DateTime LucTao { get; set; }
    [JsonPropertyName("updatedAt")]
    public DateTime LucCapNhat { get; set; }

    // Các trường lấy từ JOIN, không phải cột của bảng exams
    [JsonPropertyName("subjectCode")]
    public string? MaMon { get; set; }
    [JsonPropertyName("subjectName")]
    public string? TenMonHoc { get; set; }
    [JsonPropertyName("departmentId")]
    public int MaBoMon { get; set; }
    [JsonPropertyName("examPeriodName")]
    public string? TenDotThi { get; set; }
    [JsonPropertyName("creatorName")]
    public string? TenNguoiTao { get; set; }
    [JsonPropertyName("questionCount")]
    public int SoCauHoi { get; set; }

    [JsonPropertyName("questions")]
    public List<CauHoiDTO> CacCauHoi { get; set; } = new();
}
