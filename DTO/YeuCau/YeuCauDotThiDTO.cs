using System.ComponentModel.DataAnnotations;

using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class YeuCauDotThiDTO
{
    [JsonPropertyName("name")]
    [Required(ErrorMessage = "Vui lòng nhập tên đợt thi")]
    [StringLength(150)]
    public string Ten { get; set; } = null!;

    [JsonPropertyName("academicYear")]
    [Required(ErrorMessage = "Vui lòng nhập năm học")]
    public string NamHoc { get; set; } = null!;   // dạng 2026-2027

    [JsonPropertyName("semester")]
    [Range(1, 3, ErrorMessage = "Học kỳ phải là 1, 2 hoặc 3")]
    public int HocKy { get; set; }

    [JsonPropertyName("startDate")]
    public DateTime? NgayBatDau { get; set; }
    [JsonPropertyName("endDate")]
    public DateTime? NgayKetThuc { get; set; }
}
