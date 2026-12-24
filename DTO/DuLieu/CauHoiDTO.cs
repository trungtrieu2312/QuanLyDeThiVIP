using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class CauHoiDTO
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? HuongDanCham { get; set; }
    public bool KhoaTron { get; set; }
    // Chỉ đọc để hiển thị và in đoạn dẫn của đề cũ.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int Nhom { get; set; }
    // Không tạo mốc nội dung khác cho đề cũ chỉ vì bổ sung thuộc tính nhóm.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? DoanChung { get; set; }
    public int Id { get; set; }
    [JsonPropertyName("examId")]
    public int MaDeThi { get; set; }
    [JsonPropertyName("orderNo")]
    public int ThuTu { get; set; }
    [JsonPropertyName("content")]
    public string NoiDung { get; set; } = null!;
    [JsonPropertyName("questionType")]
    public string KieuCauHoi { get; set; } = LoaiCauHoi.TracNghiem;
    [JsonPropertyName("difficulty")]
    public string DoKho { get; set; } = "Medium";
    [JsonPropertyName("score")]
    public decimal Diem { get; set; } = 1m;

    [JsonPropertyName("options")]
    public List<DapAnDTO> CacDapAn { get; set; } = new();
}
