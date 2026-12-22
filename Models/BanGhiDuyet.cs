namespace QuanLyDeThiAPI.Models;

// Một dòng trong "lịch sử xử lý" của Trưởng bộ môn
public class BanGhiDuyet
{
    public long Id { get; set; }
    public int ExamId { get; set; }
    public string ExamCode { get; set; } = null!;
    public string ExamTitle { get; set; } = null!;
    public string SubjectName { get; set; } = null!;
    public string Action { get; set; } = null!;      // Approve | Reject
    public string Result { get; set; } = null!;      // Approved | NeedsRevision
    public string? Comment { get; set; }
    public string PerformerName { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}