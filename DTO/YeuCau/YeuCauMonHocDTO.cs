using System.ComponentModel.DataAnnotations;

using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class YeuCauMonHocDTO
{
    [JsonPropertyName("code")]
    [Required(ErrorMessage = "Vui lòng nhập mã môn học")]
    [StringLength(20)]
    public string Ma { get; set; } = null!;

    [JsonPropertyName("name")]
    [Required(ErrorMessage = "Vui lòng nhập tên môn học")]
    [StringLength(150)]
    public string Ten { get; set; } = null!;

    [JsonPropertyName("departmentId")]
    [Required(ErrorMessage = "Vui lòng chọn bộ môn")]
    public int? MaBoMon { get; set; }
}
