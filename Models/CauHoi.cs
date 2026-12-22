namespace QuanLyDeThiAPI.Models;

public class CauHoi
{
    public int Id { get; set; }
    public int ExamId { get; set; }
    public int OrderNo { get; set; }
    public string Content { get; set; } = null!;
    public string QuestionType { get; set; } = LoaiCauHoi.MultipleChoice;
    public string Difficulty { get; set; } = "Medium";
    public decimal Score { get; set; } = 1m;

    public List<DapAn> Options { get; set; } = new();
}