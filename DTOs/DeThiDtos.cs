using System.ComponentModel.DataAnnotations;

using System.Text.Json.Serialization;

namespace QuanLyDeThiAPI.DTOs;

public class YeuCauDapAn
{
    public int Id { get; set; }
    [JsonPropertyName("content")]
    [Required(ErrorMessage = "Nội dung đáp án không được để trống")]
    public string NoiDung { get; set; } = null!;

    [JsonPropertyName("isCorrect")]
    public bool Dung { get; set; }
}

public class YeuCauCauHoi
{
    public int Id { get; set; }
    public int? Nguon { get; set; }
    public bool KhoaTron { get; set; }
    public int Nhom { get; set; }
    public string? DoanChung { get; set; }
    public bool TronNhom { get; set; }
    [JsonPropertyName("content")]
    [Required(ErrorMessage = "Nội dung câu hỏi không được để trống")]
    public string NoiDung { get; set; } = null!;

    [JsonPropertyName("questionType")]
    public string KieuCauHoi { get; set; } = "MultipleChoice";   // MultipleChoice | Essay
    [JsonPropertyName("difficulty")]
    public string DoKho { get; set; } = "Medium";             // Easy | Medium | Hard

    [JsonPropertyName("score")]
    [Range(0, 100, ErrorMessage = "Điểm câu hỏi phải từ 0 đến 100")]
    public decimal Diem { get; set; } = 1;

    [JsonPropertyName("options")]
    public List<YeuCauDapAn> CacDapAn { get; set; } = new();
}

public class YeuCauDeThi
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
    public List<YeuCauCauHoi> CacCauHoi { get; set; } = new();
}
