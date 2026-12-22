namespace QuanLyDeThiAPI.Models;

public class BoMon
{
    public int Id { get; set; }
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public int? HeadUserId { get; set; }       // Trưởng bộ môn, có thể chưa gán
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public string? HeadUserName { get; set; }
}