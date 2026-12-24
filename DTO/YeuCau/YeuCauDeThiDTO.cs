using System.ComponentModel.DataAnnotations;

using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class YeuCauDeThiDTO
{
    public int? PhienBan { get; set; }
    [JsonPropertyName("title")]
    [Required(ErrorMessage = "Vui lòng nhập tiêu đề đề thi")]
    [StringLength(200)]
    public string TieuDe { get; set; } = null!;

    [JsonPropertyName("subjectId")]
    [Required(ErrorMessage = "Vui lòng chọn môn học")]
    public int? MaMonHoc { get; set; }

    [JsonPropertyName("examPeriodId")]
    public int? MaDotThi { get; set; }

    [JsonPropertyName("examType")]
    public string KieuDe { get; set; } = "Mixed";   // MultipleChoice | Essay | Mixed

    [JsonPropertyName("durationMinutes")]
    [Range(1, 600, ErrorMessage = "Thời gian làm bài phải từ 1 đến 600 phút")]
    public int SoPhut { get; set; } = 60;

    [JsonPropertyName("totalScore")]
    [Range(0.01, 999, ErrorMessage = "Tổng điểm không hợp lệ")]
    public decimal TongDiem { get; set; } = 10;

    [JsonPropertyName("notes")]
    public string? GhiChu { get; set; }

    [JsonPropertyName("questions")]
    public List<YeuCauCauHoiDTO> CacCauHoi { get; set; } = new();
}
