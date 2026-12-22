using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Services;

namespace QuanLyDeThiAPI.Controllers;

[ApiController]
[Route("api/exams")]
[Authorize]
public class DeThiController : ControllerBase
{
    private readonly DeThiDAL _deThi;
    private readonly MonHocDAL _monHoc;
    private readonly DotThiDAL _dotThi;
    private readonly BoMonDAL _boMon;
    private readonly NguoiDungDAL _nguoiDung;

    public DeThiController(DeThiDAL deThi, MonHocDAL monHoc,
        DotThiDAL dotThi, BoMonDAL boMon, NguoiDungDAL nguoiDung)
    {
        _deThi = deThi;
        _monHoc = monHoc;
        _dotThi = dotThi;
        _boMon = boMon;
        _nguoiDung = nguoiDung;
    }

    private int MaNguoiDungHienTai => int.Parse(User.FindFirst("sub")!.Value);

    // ===== GIÁO VIÊN: TRA CỨU ĐỀ CỦA MÌNH =====
    // GET /api/exams?keyword=c#&subjectId=1&examPeriodId=1&status=Draft
    [HttpGet]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult GetMine([FromQuery] string? keyword, [FromQuery] int? subjectId,
        [FromQuery] int? examPeriodId, [FromQuery] string? status)
    {
        return Ok(_deThi.Search(MaNguoiDungHienTai, keyword, subjectId, examPeriodId, status));
    }

    // Xem chi tiết đề kèm câu hỏi và đáp án
    [HttpGet("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult GetById(int id)
    {
        var (exam, error) = TaiDeThiCuaMinh(id, true);
        if (error != null) return error;
        return Ok(exam);
    }

    // Lịch sử xử lý của đề (để đọc nhận xét khi đề bị trả về)
    [HttpGet("{id:int}/history")]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult GetHistory(int id)
    {
        var (_, error) = TaiDeThiCuaMinh(id);
        if (error != null) return error;
        return Ok(_deThi.GetHistory(id));
    }

    // ===== GIÁO VIÊN: TẠO ĐỀ =====
    [HttpPost]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult Create(YeuCauDeThi req)
    {
        var teacher = _nguoiDung.LayTheoId(MaNguoiDungHienTai);
        if (teacher?.DepartmentId == null)
            return BadRequest(new { message = "Tài khoản chưa thuộc bộ môn nào, hãy liên hệ Admin" });

        var error = KiemTraYeuCau(req, teacher.DepartmentId.Value, null);
        if (error != null) return BadRequest(new { message = error });

        var exam = new DeThi
        {
            Title = req.Title.Trim(),
            SubjectId = req.SubjectId!.Value,
            ExamPeriodId = req.ExamPeriodId,
            CreatedBy = MaNguoiDungHienTai,
            ExamType = req.ExamType,
            DurationMinutes = req.DurationMinutes,
            TotalScore = req.TotalScore,
            Notes = req.Notes?.Trim()
        };

        int id = _deThi.Insert(exam, TaoCauHoi(req));
        return CreatedAtAction(nameof(GetById), new { id }, _deThi.GetById(id, true));
    }

    // ===== GIÁO VIÊN: SỬA ĐỀ =====
    [HttpPut("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult Update(int id, YeuCauDeThi req)
    {
        var (exam, loadError) = TaiDeThiCuaMinh(id);
        if (loadError != null) return loadError;

        if (!QuyTrinhDeThi.CoTheGiaoVienSua(exam!.Status))
            return BadRequest(new { message = "Chỉ sửa được đề ở trạng thái Nháp hoặc Yêu cầu chỉnh sửa" });

        var teacher = _nguoiDung.LayTheoId(MaNguoiDungHienTai);
        if (teacher?.DepartmentId == null)
            return BadRequest(new { message = "Tài khoản chưa thuộc bộ môn nào, hãy liên hệ Admin" });

        var error = KiemTraYeuCau(req, teacher.DepartmentId.Value, exam.ExamPeriodId);
        if (error != null) return BadRequest(new { message = error });

        exam.Title = req.Title.Trim();
        exam.SubjectId = req.SubjectId!.Value;
        exam.ExamPeriodId = req.ExamPeriodId;
        exam.ExamType = req.ExamType;
        exam.DurationMinutes = req.DurationMinutes;
        exam.TotalScore = req.TotalScore;
        exam.Notes = req.Notes?.Trim();

        _deThi.Update(exam, TaoCauHoi(req), MaNguoiDungHienTai);
        return Ok(_deThi.GetById(id, true));
    }

    // ===== GIÁO VIÊN: GỬI ĐỀ DUYỆT =====
    [HttpPost("{id:int}/submit")]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult Submit(int id)
    {
        var (exam, loadError) = TaiDeThiCuaMinh(id, true);
        if (loadError != null) return loadError;

        if (!QuyTrinhDeThi.CoTheGiaoVienSua(exam!.Status))
            return BadRequest(new { message = "Chỉ gửi duyệt được đề ở trạng thái Nháp hoặc Yêu cầu chỉnh sửa" });

        var errors = QuyTrinhDeThi.KiemTraNoiDung(exam);
        if (errors.Count > 0)
            return BadRequest(new { message = "Đề chưa đủ điều kiện gửi duyệt", errors });

        var dept = _boMon.LayTheoId(exam.DepartmentId);
        if (dept?.HeadUserId == null)
            return BadRequest(new { message = "Bộ môn chưa có Trưởng bộ môn, hãy liên hệ Admin" });

        bool ok = _deThi.ChangeStatus(id, exam.Status, TrangThaiDeThi.Pending, HanhDongDeThi.Submit, MaNguoiDungHienTai, null);
        if (!ok)
            return Conflict(new { message = "Trạng thái đề vừa bị thay đổi, hãy tải lại rồi thử lại" });

        return Ok(new { message = "Đã gửi đề cho Trưởng bộ môn duyệt", status = TrangThaiDeThi.Pending });
    }

    // ===== HÀM PHỤ =====

    // Lấy đề và bảo đảm đề này do chính người đăng nhập soạn
    private (DeThi? deThi, IActionResult? loi) TaiDeThiCuaMinh(int id, bool kemCauHoi = false)
    {
        var deThi = _deThi.GetById(id, kemCauHoi);
        if (deThi == null)
            return (null, NotFound(new { message = "Không tìm thấy đề thi" }));
        if (deThi.CreatedBy != MaNguoiDungHienTai)
            return (null, StatusCode(403, new { message = "Bạn chỉ được thao tác trên đề do mình soạn" }));
        return (deThi, null);
    }

    // Kiểm tra dữ liệu gửi lên (khi lưu nháp chỉ kiểm tra "đúng dạng", việc "đủ điều kiện" để lúc gửi duyệt)
    private string? KiemTraYeuCau(YeuCauDeThi req, int maBoMonGiaoVien, int? maDotThiHienTai)
    {
        var monHoc = _monHoc.GetById(req.SubjectId!.Value);
        if (monHoc == null || !monHoc.IsActive)
            return "Môn học không tồn tại hoặc đã bị ẩn";
        if (monHoc.DepartmentId != maBoMonGiaoVien)
            return "Bạn chỉ được soạn đề cho môn học thuộc bộ môn của mình";

        if (req.ExamPeriodId.HasValue)
        {
            var dotThi = _dotThi.GetById(req.ExamPeriodId.Value);
            if (dotThi == null) return "Đợt thi không tồn tại";
            if (dotThi.IsClosed && dotThi.Id != maDotThiHienTai) return "Đợt thi đã đóng";
        }

        if (!LoaiDeThi.All.Contains(req.ExamType))
            return "Loại đề không hợp lệ (MultipleChoice, Essay hoặc Mixed)";

        for (int i = 0; i < req.Questions.Count; i++)
        {
            var q = req.Questions[i];
            int no = i + 1;

            if (!LoaiCauHoi.All.Contains(q.QuestionType))
                return $"Câu {no}: loại câu hỏi không hợp lệ (MultipleChoice hoặc Essay)";
            if (!DoKho.All.Contains(q.Difficulty))
                return $"Câu {no}: độ khó không hợp lệ (Easy, Medium hoặc Hard)";
            if (req.ExamType == LoaiDeThi.MultipleChoice && q.QuestionType != LoaiCauHoi.MultipleChoice)
                return $"Câu {no}: đề trắc nghiệm chỉ gồm câu trắc nghiệm";
            if (req.ExamType == LoaiDeThi.Essay && q.QuestionType != LoaiCauHoi.Essay)
                return $"Câu {no}: đề tự luận chỉ gồm câu tự luận";
            if (q.QuestionType == LoaiCauHoi.Essay && q.Options.Count > 0)
                return $"Câu {no}: câu tự luận không có đáp án";
            if (q.Options.Count > 6)
                return $"Câu {no}: tối đa 6 đáp án";
        }

        return null;
    }

    // Đổi dữ liệu gửi lên thành Model (OrderNo và Label do Repository đánh số)
    private static List<CauHoi> TaoCauHoi(YeuCauDeThi req)
    {
        return req.Questions.Select(q => new CauHoi
        {
            Content = q.Content.Trim(),
            QuestionType = q.QuestionType,
            Difficulty = q.Difficulty,
            Score = q.Score,
            Options = q.Options.Select(o => new DapAn
            {
                Content = o.Content.Trim(),
                IsCorrect = o.IsCorrect
            }).ToList()
        }).ToList();
    }
}