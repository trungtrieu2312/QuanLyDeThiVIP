using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Services;

namespace QuanLyDeThiAPI.Controllers;

[ApiController]
[Route("api/printing")]
[Authorize(Roles = VaiTroHeThong.KhaoThi)]   // cả controller chỉ Khảo thí được vào
public class InAnController : ControllerBase
{
    // Khảo thí chỉ thấy đề từ trạng thái Đã duyệt trở đi
    private static readonly string[] VisibleStatuses =
        { TrangThaiDeThi.Approved, TrangThaiDeThi.ReadyToPrint, TrangThaiDeThi.Printed };

    private readonly DeThiDAL _exams;
    private readonly XuatPdfService _pdf;
    private readonly GhiNhatKy _log;

    public InAnController(DeThiDAL exams, XuatPdfService pdf, GhiNhatKy log )
    {
        _exams = exams;
        _pdf = pdf;
        _log = log;
    }

    private int MaNguoiDungHienTai => int.Parse(User.FindFirst("sub")!.Value);

    // ===== TRA CỨU ĐỀ ĐÃ DUYỆT =====
    // GET /api/printing?keyword=c#&subjectId=1&examPeriodId=1&status=Approved
    [HttpGet]
    public IActionResult Search([FromQuery] string? keyword, [FromQuery] int? subjectId,
        [FromQuery] int? examPeriodId, [FromQuery] string? status)
    {
        var list = _exams.Search(null, keyword, subjectId, examPeriodId, status, approvedOnward: true);
        return Ok(list);
    }

    [HttpGet("{id:int}")]
    public IActionResult GetById(int id)
    {
        var exam = LoadExam(id, true);
        return exam == null ? NotFound(new { message = "Không tìm thấy đề thi" }) : Ok(exam);
    }

    [HttpGet("{id:int}/history")]
    public IActionResult GetHistory(int id)
    {
        if (LoadExam(id) == null) return NotFound(new { message = "Không tìm thấy đề thi" });
        return Ok(_exams.GetHistory(id));
    }

    // ===== KIỂM TRA TÍNH HỢP LỆ =====
    // POST (không phải GET) vì mỗi lần kiểm tra được ghi vào lịch sử
    [HttpPost("{id:int}/validate")]
    public IActionResult Validate(int id)
    {
        var exam = LoadExam(id, true);
        if (exam == null) return NotFound(new { message = "Không tìm thấy đề thi" });

        var items = QuyTrinhDeThi.RunPrintChecks(exam);
        bool valid = items.All(i => i.Passed);

        string summary = valid
            ? "Kiểm tra hợp lệ: ĐẠT"
            : "Kiểm tra hợp lệ: KHÔNG ĐẠT - " + string.Join("; ", items.Where(i => !i.Passed).Select(i => $"{i.Name}: {i.Message}"));
        _exams.AddHistory(id, HanhDongDeThi.Validate, exam.Status, MaNguoiDungHienTai, summary);

        return Ok(new { examId = id, code = exam.Code, status = exam.Status, isValid = valid, items });
    }

    // ===== XÁC NHẬN ĐỦ ĐIỀU KIỆN IN =====
    [HttpPost("{id:int}/ready")]
    public IActionResult MarkReady(int id)
    {
        var exam = LoadExam(id, true);
        if (exam == null) return NotFound(new { message = "Không tìm thấy đề thi" });

        if (exam.Status != TrangThaiDeThi.Approved)
            return BadRequest(new { message = "Đề đã được xác nhận đủ điều kiện in trước đó" });

        // Kiểm tra lại ở server, không tin vào lần gọi /validate trước đó
        var items = QuyTrinhDeThi.RunPrintChecks(exam);
        if (items.Any(i => !i.Passed))
            return BadRequest(new { message = "Đề chưa đủ điều kiện in", items });

        bool ok = _exams.ChangeStatus(id, TrangThaiDeThi.Approved, TrangThaiDeThi.ReadyToPrint,
            HanhDongDeThi.ReadyToPrint, MaNguoiDungHienTai, "Đã kiểm tra hợp lệ, đủ điều kiện in");
        if (!ok)
            return Conflict(new { message = "Trạng thái đề vừa bị thay đổi, hãy tải lại rồi thử lại" });

        return Ok(new { message = "Đề đã sẵn sàng để in", status = TrangThaiDeThi.ReadyToPrint });
    }

    // ===== IN / XUẤT PDF =====
    // GET /api/printing/1/pdf?copies=3&outputType=PDF     (tải file về)
    // GET /api/printing/1/pdf?copies=3&outputType=Print   (mở trong trình duyệt để in)
    [HttpGet("{id:int}/pdf")]
    public IActionResult GetPdf(int id, [FromQuery] int copies = 1, [FromQuery] string outputType = "PDF")
    {
        if (copies < 1 || copies > 500)
            return BadRequest(new { message = "Số bản phải từ 1 đến 500" });
        if (outputType != "PDF" && outputType != "Print")
            return BadRequest(new { message = "Kiểu xuất phải là PDF hoặc Print" });

        var exam = LoadExam(id, true);
        if (exam == null) return NotFound(new { message = "Không tìm thấy đề thi" });

        if (exam.Status != TrangThaiDeThi.ReadyToPrint && exam.Status != TrangThaiDeThi.Printed)
            return BadRequest(new { message = "Chỉ in hoặc xuất PDF được đề đã xác nhận đủ điều kiện in" });

        // Tạo PDF trước, thành công mới ghi nhật ký (lỗi tạo PDF thì không bị tính là đã in)
        byte[] bytes;
        try
        {
            bytes = _pdf.TaoPdfDeThi(exam);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                message = "LỖI TẠO PDF: " + ex.GetType().Name + " - " + ex.Message
                + (ex.InnerException != null ? " | " + ex.InnerException.Message : "")
            });
        }

        try
        {
            _exams.RecordPrint(id, exam.Status, MaNguoiDungHienTai, copies, outputType);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "LỖI GHI NHẬT KÝ IN: " + ex.GetType().Name + " - " + ex.Message });
        }

        _log.Log(outputType == "Print" ? "PrintExam" : "ExportPdf", "Exam", id, $"{exam.Code}: {copies} bản");

        string fileName = $"{exam.Code}.pdf";
        if (outputType == "Print")
        {
            Response.Headers["Content-Disposition"] = $"inline; filename=\"{fileName}\"";
            return File(bytes, "application/pdf");
        }
        return File(bytes, "application/pdf", fileName);
    }

    // Chỉ trả về đề thuộc nhóm Khảo thí được xem
    private DeThi? LoadExam(int id, bool withQuestions = false)
    {
        var exam = _exams.GetById(id, withQuestions);
        return exam != null && VisibleStatuses.Contains(exam.Status) ? exam : null;
    }
}