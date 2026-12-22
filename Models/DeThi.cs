namespace QuanLyDeThiAPI.Models;

public class DeThi
{
    public int Id { get; set; }
    public string Code { get; set; } = null!;
    public string Title { get; set; } = null!;
    public int SubjectId { get; set; }
    public int? ExamPeriodId { get; set; }
    public int CreatedBy { get; set; }
    public string ExamType { get; set; } = LoaiDeThi.Mixed;
    public int DurationMinutes { get; set; } = 60;
    public decimal TotalScore { get; set; } = 10m;
    public string? Notes { get; set; }
    public string Status { get; set; } = TrangThaiDeThi.Draft;
    public DateTime? SubmittedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Các trường lấy từ JOIN, không phải cột của bảng exams
    public string? SubjectCode { get; set; }
    public string? SubjectName { get; set; }
    public int DepartmentId { get; set; }
    public string? ExamPeriodName { get; set; }
    public string? CreatorName { get; set; }
    public int QuestionCount { get; set; }

    public List<CauHoi> Questions { get; set; } = new();
}