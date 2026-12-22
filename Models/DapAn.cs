namespace QuanLyDeThiAPI.Models;

public class DapAn
{
    public int Id { get; set; }
    public int QuestionId { get; set; }
    public string Label { get; set; } = null!;   // A, B, C, D
    public string Content { get; set; } = null!;
    public bool IsCorrect { get; set; }
}