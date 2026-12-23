using System.Text.Json.Serialization;

namespace QuanLyDeThiAPI.Models;

// Kết quả phân trang
public class KetQuaPhanTrang<T>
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
public class BanGhiLichSu
{
    public int? PhienBan { get; set; }
    public int? BanPdf { get; set; }
    public long Id { get; set; }
    [JsonPropertyName("examId")]
    public int MaDeThi { get; set; }
    [JsonPropertyName("examCode")]
    public string MaDe { get; set; } = null!;
    [JsonPropertyName("examTitle")]
    public string TieuDeThi { get; set; } = null!;
    [JsonPropertyName("action")]
    public string HanhDong { get; set; } = null!;
    [JsonPropertyName("fromStatus")]
    public string? TrangThaiCu { get; set; }
    [JsonPropertyName("toStatus")]
    public string TrangThaiMoi { get; set; } = null!;
    [JsonPropertyName("performerName")]
    public string TenNguoiThucHien { get; set; } = null!;
    [JsonPropertyName("comment")]
    public string? NhanXet { get; set; }
    [JsonPropertyName("createdAt")]
    public DateTime LucTao { get; set; }
}

// Một dòng nhật ký hoạt động
public class NhatKyHoatDong
{
    public string? MaPhien { get; set; }
    public string? ThietBi { get; set; }
    public int? KetQua { get; set; }
    public long Id { get; set; }
    [JsonPropertyName("userId")]
    public int? MaNguoiDung { get; set; }
    [JsonPropertyName("userName")]
    public string? TenNguoiDung { get; set; }   // lấy từ bảng người dùng
    [JsonPropertyName("action")]
    public string HanhDong { get; set; } = null!;
    [JsonPropertyName("entityType")]
    public string? LoaiDoiTuong { get; set; }
    [JsonPropertyName("entityId")]
    public int? MaDoiTuong { get; set; }
    [JsonPropertyName("detail")]
    public string? ChiTiet { get; set; }
    [JsonPropertyName("ipAddress")]
    public string? DiaChiIp { get; set; }
    [JsonPropertyName("createdAt")]
    public DateTime LucTao { get; set; }
}

// Thống kê
public record MucDem(
    [property: JsonPropertyName("name")] string Ten,
    [property: JsonPropertyName("count")] int SoLuong);

public class DuLieuThongKe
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
    public List<MucDem> DeTheoTrangThai { get; set; } = new();
    [JsonPropertyName("examsByDepartment")]
    public List<MucDem> DeTheoBoMon { get; set; } = new();
    [JsonPropertyName("examsBySubject")]
    public List<MucDem> DeTheoMonHoc { get; set; } = new();
    [JsonPropertyName("examsByTeacher")]
    public List<MucDem> DeTheoGiaoVien { get; set; } = new();
    [JsonPropertyName("usersByRole")]
    public List<MucDem> NguoiDungTheoVaiTro { get; set; } = new();
}