namespace QuanLyDeThiAPI.Models;

// Kết quả phân trang
public class KetQuaPhanTrang<T>
{
    public int Total { get; set; }       // tổng số dòng thỏa điều kiện lọc
    public int Page { get; set; }
    public int PageSize { get; set; }
    public List<T> Items { get; set; } = new();
}

// Một dòng lịch sử xử lý đề (toàn hệ thống)
public class BanGhiLichSu
{
    public long Id { get; set; }
    public int ExamId { get; set; }
    public string ExamCode { get; set; } = null!;
    public string ExamTitle { get; set; } = null!;
    public string Action { get; set; } = null!;
    public string? FromStatus { get; set; }
    public string ToStatus { get; set; } = null!;
    public string PerformerName { get; set; } = null!;
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}

// Một dòng nhật ký hoạt động
public class NhatKyHoatDong
{
    public long Id { get; set; }
    public int? UserId { get; set; }
    public string? UserName { get; set; }   // lấy từ JOIN users
    public string Action { get; set; } = null!;
    public string? EntityType { get; set; }
    public int? EntityId { get; set; }
    public string? Detail { get; set; }
    public string? IpAddress { get; set; }
    public DateTime CreatedAt { get; set; }
}

// Thống kê
public record MucDem(string Name, int Count);

public class StatsDto
{
    public int TotalUsers { get; set; }
    public int LockedUsers { get; set; }
    public int TotalDepartments { get; set; }
    public int TotalSubjects { get; set; }
    public int TotalExamPeriods { get; set; }
    public int TotalExams { get; set; }
    public int PrintEvents { get; set; }    // số lần in/xuất
    public int TotalCopies { get; set; }    // tổng số bản đã in

    public List<MucDem> ExamsByStatus { get; set; } = new();
    public List<MucDem> ExamsByDepartment { get; set; } = new();
    public List<MucDem> ExamsBySubject { get; set; } = new();
    public List<MucDem> ExamsByTeacher { get; set; } = new();
    public List<MucDem> UsersByRole { get; set; } = new();
}