using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

// Kết quả phân trang

public class KetQuaPhanTrangDTO<T>
{
    [JsonPropertyName("total")]
    public int Tong { get; set; }       // tổng số dòng thỏa điều kiện lọc
    [JsonPropertyName("page")]
    public int Trang { get; set; }
    [JsonPropertyName("pageSize")]
    public int KichThuocTrang { get; set; }
    [JsonPropertyName("items")]
    public List<T> DanhSach { get; set; } = new();
}

// Một dòng lịch sử xử lý đề (toàn hệ thống)
