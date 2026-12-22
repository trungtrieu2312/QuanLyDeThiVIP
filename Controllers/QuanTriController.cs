using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;

namespace QuanLyDeThiAPI.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = VaiTroHeThong.Admin)]   // cả controller chỉ Admin được vào
public class QuanTriController : ControllerBase
{
    private readonly DeThiDAL _exams;
    private readonly NhatKyHoatDongDAL _logs;
    private readonly ThongKeDAL _stats;

    public QuanTriController(DeThiDAL exams, NhatKyHoatDongDAL logs, ThongKeDAL stats)
    {
        _exams = exams;
        _logs = logs;
        _stats = stats;
    }

    // ===== XEM TOÀN BỘ ĐỀ THI (chỉ xem, không sửa) =====
    // GET /api/admin/exams?keyword=c#&departmentId=1&subjectId=1&examPeriodId=1&status=Pending&createdBy=2
    [HttpGet("exams")]
    public IActionResult GetExams([FromQuery] string? keyword, [FromQuery] int? subjectId,
        [FromQuery] int? examPeriodId, [FromQuery] string? status,
        [FromQuery] int? departmentId, [FromQuery] int? createdBy)
    {
        return Ok(_exams.Search(createdBy, keyword, subjectId, examPeriodId, status, departmentId: departmentId));
    }

    [HttpGet("exams/{id:int}")]
    public IActionResult GetExam(int id)
    {
        var exam = _exams.GetById(id, true);
        return exam == null ? NotFound(new { message = "Không tìm thấy đề thi" }) : Ok(exam);
    }

    [HttpGet("exams/{id:int}/history")]
    public IActionResult GetExamHistory(int id)
    {
        if (_exams.GetById(id) == null) return NotFound(new { message = "Không tìm thấy đề thi" });
        return Ok(_exams.GetHistory(id));
    }

    // ===== LỊCH SỬ XỬ LÝ TOÀN HỆ THỐNG =====
    // GET /api/admin/history?userId=3&action=Reject&status=NeedsRevision&from=2026-11-01&to=2026-11-30&page=1&pageSize=20
    [HttpGet("history")]
    public IActionResult GetHistory([FromQuery] int? examId, [FromQuery] int? userId,
        [FromQuery] string? action, [FromQuery] string? status,
        [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        if (from.HasValue && to.HasValue && from > to)
            return BadRequest(new { message = "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc" });

        return Ok(_exams.SearchHistory(examId, userId, action, status, from, to, page, pageSize));
    }

    // ===== NHẬT KÝ HOẠT ĐỘNG =====
    // GET /api/admin/logs?userId=1&action=Login&keyword=admin&from=2026-11-01&to=2026-11-30&page=1&pageSize=20
    [HttpGet("logs")]
    public IActionResult GetLogs([FromQuery] int? userId, [FromQuery] string? action,
        [FromQuery] string? keyword, [FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        if (from.HasValue && to.HasValue && from > to)
            return BadRequest(new { message = "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc" });

        return Ok(_logs.Search(userId, action, keyword, from, to, page, pageSize));
    }

    // Các loại hành động đã có trong nhật ký (để làm ô chọn lọc)
    [HttpGet("logs/actions")]
    public IActionResult GetLogActions()
    {
        return Ok(_logs.GetActions());
    }

    // ===== THỐNG KÊ TỔNG QUAN =====
    [HttpGet("stats")]
    public IActionResult GetStats()
    {
        return Ok(_stats.LayThongKe());
    }
}