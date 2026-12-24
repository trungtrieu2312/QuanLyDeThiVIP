using System.ComponentModel.DataAnnotations;

using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class YeuCauDuyetDTO
{
    public int? PhienBan { get; set; }
    [JsonPropertyName("comment")]
    [StringLength(1000, ErrorMessage = "Nhận xét tối đa 1000 ký tự")]
    public string? NhanXet { get; set; }
}
