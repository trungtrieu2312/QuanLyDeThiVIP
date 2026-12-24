using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class YeuCauKhoaNguoiDungDTO
{
    [JsonPropertyName("isLocked")]
    public bool DaKhoa { get; set; }
}
