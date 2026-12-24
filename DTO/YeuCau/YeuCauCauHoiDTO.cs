using System.ComponentModel.DataAnnotations;

using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class YeuCauCauHoiDTO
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
    public List<YeuCauDapAnDTO> CacDapAn { get; set; } = new();
}
