namespace QuanLyDeThiAPI.Models;

public class DotThi
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string AcademicYear { get; set; } = null!;  // VD: 2026-2027
    public int Semester { get; set; }                  // 1, 2 hoặc 3 (học kỳ hè)
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsClosed { get; set; }
    public DateTime CreatedAt { get; set; }
}