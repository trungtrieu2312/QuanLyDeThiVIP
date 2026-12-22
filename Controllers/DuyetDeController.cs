using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Services;

namespace QuanLyDeThiAPI.Controllers;

[ApiController]
[Route("api/reviews")]
[Authorize(Roles = VaiTroHeThong.TruongBoMon)]   // cả controller chỉ Trưởng bộ môn được vào
public class DuyetDeController : ControllerBase
{
    private readonly DeThiDAL _exams;
    private readonly BoMonDAL _depts;
    private readonly NguoiDungDAL _users;

    public DuyetDeController(DeThiDAL exams, BoMonDAL depts, NguoiDungDAL users)
    {
        _exams = exams;
        _depts = depts;
        _users = users;
    }

    private int MaNguoiDungHienTai => int.Parse(User.FindFirst("sub")!.Value);

    // ===== DANH SÁCH ĐỀ CỦA BỘ MÔN (không gồm đề Nháp) =====
    // GET /api/reviews?status=Pending&keyword=c#&subjectId=1&examPeriodId=1
    [HttpGet]
    public IActionResult GetAll([FromQuery] string? keyword, [FromQuery] int? subjectId,
        [FromQuery] int? examPeriodId, [FromQuery] string? status)
    {
        var me = _users.LayTheoId(MaNguoiDungHienTai);
        if (me?.DepartmentId == null)
            return BadRequest(new { message = "Tài khoản chưa thuộc bộ môn nào, hãy liên hệ Admin" });

        var list = _exams.Search(null, keyword, subjectId, examPeriodId, status,
            departmentId: me.DepartmentId, excludeDraft: true);
        return Ok(list);
    }

    // ===== XEM VÀ ĐÁNH GIÁ ĐỀ =====
    // Trả về đề đầy đủ (kèm đáp án đúng) và bảng thống kê để đánh giá cấu trúc, mức độ
    [HttpGet("{id:int}")]
    public IActionResult GetById(int id)
    {
        var (exam, _, error) = LoadExam(id, true);
        if (error != null) return error;

        var summary = new
        {
            questionCount = exam!.Questions.Count,
            sumOfQuestionScores = exam.Questions.Sum(q => q.Score),
            examTotalScore = exam.TotalScore,
            byType = exam.Questions.GroupBy(q => q.QuestionType).ToDictionary(g => g.Key, g => g.Count()),
            byDifficulty = exam.Questions.GroupBy(q => q.Difficulty).ToDictionary(g => g.Key, g => g.Count()),
            contentWarnings = QuyTrinhDeThi.KiemTraNoiDung(exam)   // rỗng = không có cảnh báo
        };

        return Ok(new { exam, summary });
    }

    // Lịch sử xử lý của MỘT đề
    [HttpGet("{id:int}/history")]
    public IActionResult GetExamHistory(int id)
    {
        var (_, _, error) = LoadExam(id);
        if (error != null) return error;
        return Ok(_exams.GetHistory(id));
    }

    // ===== XEM LỊCH SỬ XỬ LÝ: các đề đã duyệt / trả về của cả bộ môn =====
    [HttpGet("history")]
    public IActionResult GetProcessed()
    {
        var me = _users.LayTheoId(MaNguoiDungHienTai);
        if (me?.DepartmentId == null)
            return BadRequest(new { message = "Tài khoản chưa thuộc bộ môn nào, hãy liên hệ Admin" });

        return Ok(_exams.GetProcessedByDepartment(me.DepartmentId.Value));
    }

    // ===== DUYỆT ĐỀ =====
    [HttpPost("{id:int}/approve")]
    public IActionResult Approve(int id, YeuCauDuyet req)
    {
        return Decide(id, TrangThaiDeThi.Approved, HanhDongDeThi.Approve,
            string.IsNullOrWhiteSpace(req.Comment) ? null : req.Comment.Trim(),
            "Đã duyệt đề thi");
    }

    // ===== YÊU CẦU CHỈNH SỬA (bắt buộc có nhận xét) =====
    [HttpPost("{id:int}/reject")]
    public IActionResult Reject(int id, YeuCauTuChoi req)
    {
        return Decide(id, TrangThaiDeThi.NeedsRevision, HanhDongDeThi.Reject,
            req.Comment.Trim(), "Đã yêu cầu giáo viên chỉnh sửa");
    }

    // ===== HÀM PHỤ =====

    // Duyệt và trả về dùng chung một luồng, chỉ khác trạng thái đích
    private IActionResult Decide(int id, string toStatus, string action, string? comment, string successMessage)
    {
        var (exam, me, error) = LoadExam(id);
        if (error != null) return error;

        var dept = _depts.LayTheoId(me!.DepartmentId!.Value);
        if (dept?.HeadUserId != me.Id)
            return StatusCode(403, new { message = "Chỉ Trưởng bộ môn được gán cho bộ môn này mới được duyệt đề, hãy liên hệ Admin" });

        if (exam!.Status != TrangThaiDeThi.Pending)
            return BadRequest(new { message = "Chỉ xử lý được đề đang ở trạng thái Chờ duyệt" });

        bool ok = _exams.ChangeStatus(id, TrangThaiDeThi.Pending, toStatus, action, me.Id, comment);
        if (!ok)
            return Conflict(new { message = "Trạng thái đề vừa bị thay đổi, hãy tải lại rồi thử lại" });

        return Ok(new { message = successMessage, status = toStatus });
    }

    // Lấy đề và bảo đảm đề thuộc bộ môn của người đang đăng nhập
    private (DeThi? exam, NguoiDung? me, IActionResult? error) LoadExam(int id, bool withQuestions = false)
    {
        var me = _users.LayTheoId(MaNguoiDungHienTai);
        if (me?.DepartmentId == null)
            return (null, null, BadRequest(new { message = "Tài khoản chưa thuộc bộ môn nào, hãy liên hệ Admin" }));

        var exam = _exams.GetById(id, withQuestions);

        // Đề không tồn tại, đề Nháp, hoặc đề của bộ môn khác: đều trả "không tìm thấy"
        // để người dùng không dò ra được đề của bộ môn khác có tồn tại hay không
        if (exam == null || exam.Status == TrangThaiDeThi.Draft || exam.DepartmentId != me.DepartmentId)
            return (null, null, NotFound(new { message = "Không tìm thấy đề thi" }));

        return (exam, me, null);
    }
}