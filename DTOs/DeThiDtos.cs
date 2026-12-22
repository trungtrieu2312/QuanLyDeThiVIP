using System.ComponentModel.DataAnnotations;

namespace QuanLyDeThiAPI.DTOs;

public class YeuCauDapAn
{
    [Required(ErrorMessage = "Nội dung đáp án không được để trống")]
    public string Content { get; set; } = null!;

    public bool IsCorrect { get; set; }
}

public class YeuCauCauHoi
{
    [Required(ErrorMessage = "Nội dung câu hỏi không được để trống")]
    public string Content { get; set; } = null!;

    public string QuestionType { get; set; } = "MultipleChoice";   // MultipleChoice | Essay
    public string Difficulty { get; set; } = "Medium";             // Easy | Medium | Hard

    [Range(0, 100, ErrorMessage = "Điểm câu hỏi phải từ 0 đến 100")]
    public decimal Score { get; set; } = 1;

    public List<YeuCauDapAn> Options { get; set; } = new();
}

public class YeuCauDeThi
{
    [Required(ErrorMessage = "Vui lòng nhập tiêu đề đề thi")]
    [StringLength(200)]
    public string Title { get; set; } = null!;

    [Required(ErrorMessage = "Vui lòng chọn môn học")]
    public int? SubjectId { get; set; }

    public int? ExamPeriodId { get; set; }

    public string ExamType { get; set; } = "Mixed";   // MultipleChoice | Essay | Mixed

    [Range(1, 600, ErrorMessage = "Thời gian làm bài phải từ 1 đến 600 phút")]
    public int DurationMinutes { get; set; } = 60;

    [Range(0.01, 999, ErrorMessage = "Tổng điểm không hợp lệ")]
    public decimal TotalScore { get; set; } = 10;

    public string? Notes { get; set; }

    public List<YeuCauCauHoi> Questions { get; set; } = new();
}