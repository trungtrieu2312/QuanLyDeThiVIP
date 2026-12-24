using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

// Kết quả phân trang

public class DuLieuThongKeDTO
{
    [JsonPropertyName("totalUsers")]
    public int TongNguoiDung { get; set; }
    [JsonPropertyName("lockedUsers")]
    public int SoNguoiBiKhoa { get; set; }
    [JsonPropertyName("totalDepartments")]
    public int TongBoMon { get; set; }
    [JsonPropertyName("totalSubjects")]
    public int TongMonHoc { get; set; }
    [JsonPropertyName("totalExamPeriods")]
    public int TongDotThi { get; set; }
    [JsonPropertyName("totalExams")]
    public int TongDeThi { get; set; }
    [JsonPropertyName("printEvents")]
    public int SoLanIn { get; set; }    // số lần in/xuất
    [JsonPropertyName("totalCopies")]
    public int TongSoBanIn { get; set; }    // tổng số bản đã in

    [JsonPropertyName("examsByStatus")]
    public List<MucDemDTO> DeTheoTrangThai { get; set; } = new();
    [JsonPropertyName("examsByDepartment")]
    public List<MucDemDTO> DeTheoBoMon { get; set; } = new();
    [JsonPropertyName("examsBySubject")]
    public List<MucDemDTO> DeTheoMonHoc { get; set; } = new();
    [JsonPropertyName("examsByTeacher")]
    public List<MucDemDTO> DeTheoGiaoVien { get; set; } = new();
    [JsonPropertyName("usersByRole")]
    public List<MucDemDTO> NguoiDungTheoVaiTro { get; set; } = new();
}
