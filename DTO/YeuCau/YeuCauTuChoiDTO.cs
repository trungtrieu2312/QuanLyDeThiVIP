using System.ComponentModel.DataAnnotations;

using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class YeuCauTuChoiDTO
{
    public int? PhienBan { get; set; }
    [JsonPropertyName("comment")]
    [Required(ErrorMessage = "Vui lòng nhập nhận xét khi yêu cầu chỉnh sửa")]
    [StringLength(1000, ErrorMessage = "Nhận xét tối đa 1000 ký tự")]
    public string NhanXet { get; set; } = null!;
}
