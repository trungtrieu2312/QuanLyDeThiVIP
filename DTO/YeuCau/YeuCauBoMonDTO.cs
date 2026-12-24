using System.ComponentModel.DataAnnotations;

using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class YeuCauBoMonDTO
{
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn khoa")]
    public int MaKhoa { get; set; }
    [JsonPropertyName("code")]
    [Required(ErrorMessage = "Vui lòng nhập mã bộ môn")]
    [StringLength(20)]
    public string Ma { get; set; } = null!;

    [JsonPropertyName("name")]
    [Required(ErrorMessage = "Vui lòng nhập tên bộ môn")]
    [StringLength(150)]
    public string Ten { get; set; } = null!;
}
