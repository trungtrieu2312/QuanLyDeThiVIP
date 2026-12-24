using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class YeuCauDatTruongBoMonDTO
{
    [JsonPropertyName("userId")]
    public int? MaNguoiDung { get; set; }   // null = bỏ gán Trưởng bộ môn
}
