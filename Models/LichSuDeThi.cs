namespace QuanLyDeThiAPI.Models;

public class LichSuDeThi
{
    public long Id { get; set; }
    public int ExamId { get; set; }
    public string Action { get; set; } = null!;
    public string? FromStatus { get; set; }
    public string ToStatus { get; set; } = null!;
    public int PerformedBy { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }

    public string? PerformerName { get; set; }   // lấy từ JOIN users
}