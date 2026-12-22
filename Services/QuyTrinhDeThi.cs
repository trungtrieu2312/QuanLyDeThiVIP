using QuanLyDeThiAPI.Models;

namespace QuanLyDeThiAPI.Services;

public static class QuyTrinhDeThi
{
    // Giáo viên chỉ được sửa đề đang là Nháp hoặc bị yêu cầu chỉnh sửa
    public static bool CoTheGiaoVienSua(string trangThai) =>
        trangThai == TrangThaiDeThi.Draft || trangThai == TrangThaiDeThi.NeedsRevision;

    // Kiểm tra nội dung đề đã đủ để gửi duyệt chưa. exam.Questions phải được nạp đủ.
    public static List<string> KiemTraNoiDung(DeThi deThi)
    {
        var loi = new List<string>();

        if (deThi.Questions.Count == 0)
        {
            loi.Add("Đề chưa có câu hỏi nào");
            return loi;
        }

        foreach (var cauHoi in deThi.Questions)
        {
            if (cauHoi.QuestionType != LoaiCauHoi.MultipleChoice) continue;

            if (cauHoi.Options.Count < 2)
                loi.Add($"Câu {cauHoi.OrderNo}: câu trắc nghiệm cần ít nhất 2 đáp án");
            if (cauHoi.Options.Count(dapAn => dapAn.IsCorrect) != 1)
                loi.Add($"Câu {cauHoi.OrderNo}: phải có đúng 1 đáp án đúng");
        }

        decimal tong = deThi.Questions.Sum(cauHoi => cauHoi.Score);
        if (tong != deThi.TotalScore)
            loi.Add($"Tổng điểm các câu ({tong}) khác tổng điểm của đề ({deThi.TotalScore})");

        return loi;
    }

    // Bảng kiểm tra trước khi in: 4 mục. exam.Questions phải được nạp đủ.
    public static List<MucKiemTra> RunPrintChecks(DeThi exam)
    {
        var items = new List<MucKiemTra>();

        // 1. Trạng thái duyệt
        bool approved = exam.Status == TrangThaiDeThi.Approved
                     || exam.Status == TrangThaiDeThi.ReadyToPrint
                     || exam.Status == TrangThaiDeThi.Printed;
        items.Add(new MucKiemTra("Trạng thái duyệt", approved,
            approved ? "Đề đã được Trưởng bộ môn duyệt" : "Đề chưa được duyệt"));

        // 2. Đủ thông tin
        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(exam.Title)) missing.Add("tiêu đề");
        if (exam.ExamPeriodId == null) missing.Add("đợt thi");
        if (exam.DurationMinutes <= 0) missing.Add("thời gian làm bài");
        if (exam.TotalScore <= 0) missing.Add("tổng điểm");
        items.Add(new MucKiemTra("Đủ thông tin", missing.Count == 0,
            missing.Count == 0 ? "Đủ tiêu đề, đợt thi, thời gian, tổng điểm"
                               : "Thiếu: " + string.Join(", ", missing)));

        // 3. Đúng định dạng
        var formatErrors = new List<string>();
        if (!LoaiDeThi.All.Contains(exam.ExamType))
            formatErrors.Add("Loại đề không hợp lệ");

        foreach (var q in exam.Questions)
        {
            if (string.IsNullOrWhiteSpace(q.Content))
                formatErrors.Add($"Câu {q.OrderNo}: nội dung trống");
            if (exam.ExamType == LoaiDeThi.MultipleChoice && q.QuestionType != LoaiCauHoi.MultipleChoice)
                formatErrors.Add($"Câu {q.OrderNo}: đề trắc nghiệm chỉ gồm câu trắc nghiệm");
            if (exam.ExamType == LoaiDeThi.Essay && q.QuestionType != LoaiCauHoi.Essay)
                formatErrors.Add($"Câu {q.OrderNo}: đề tự luận chỉ gồm câu tự luận");
            if (q.QuestionType == LoaiCauHoi.Essay && q.Options.Count > 0)
                formatErrors.Add($"Câu {q.OrderNo}: câu tự luận không có đáp án");
            if (q.Options.Any(o => string.IsNullOrWhiteSpace(o.Content)))
                formatErrors.Add($"Câu {q.OrderNo}: có đáp án trống");
        }
        items.Add(new MucKiemTra("Đúng định dạng", formatErrors.Count == 0,
            formatErrors.Count == 0 ? "Loại đề và loại câu hỏi hợp lệ" : string.Join("; ", formatErrors)));

        // 4. Đúng cấu trúc: dùng lại hàm kiểm tra nội dung đã có
        var loiCauTruc = KiemTraNoiDung(exam);
        items.Add(new MucKiemTra("Đúng cấu trúc", loiCauTruc.Count == 0,
            loiCauTruc.Count == 0 ? "Có câu hỏi, đáp án đúng, tổng điểm khớp" : string.Join("; ", loiCauTruc)));

        return items;
    }
}