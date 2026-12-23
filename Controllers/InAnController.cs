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
    private static readonly string[] TrangThaiHienThi =
        { TrangThaiDeThi.DaDuyet, TrangThaiDeThi.SanSangIn, TrangThaiDeThi.DaIn };

    private readonly DeThiDAL _deThi;
    private readonly DichVuXuatPdf _pdf;
    private readonly GhiNhatKy _ghiNhatKy;

    public InAnController(DeThiDAL danhSachDeThi, DichVuXuatPdf pdf, GhiNhatKy nhatKy )
    {
        _deThi = danhSachDeThi;
        _pdf = pdf;
        _ghiNhatKy = nhatKy;
    }

    private int MaNguoiDungHienTai => int.Parse(User.FindFirst("sub")!.Value);

    // ===== TRA CỨU ĐỀ ĐÃ DUYỆT =====
    // GET /api/printing?keyword=c#&subjectId=1&examPeriodId=1&status=Approved
    [HttpGet]
    public IActionResult TimKiem([FromQuery(Name = "keyword")] string? tuKhoa, [FromQuery(Name = "subjectId")] int? maMonHoc,
        [FromQuery(Name = "examPeriodId")] int? maDotThi, [FromQuery(Name = "status")] string? trangThai)
    {
        var danhSach = _deThi.TimKiem(null, tuKhoa, maMonHoc, maDotThi, trangThai, tuLucDuyet: true);
        return Ok(danhSach);
    }

    [HttpGet("{id:int}")]
    public IActionResult LayTheoId(int id)
    {
        var deThi = TaiDeThi(id, true);
        return deThi == null ? NotFound(new { message = "Không tìm thấy đề thi" }) : Ok(deThi);
    }

    [HttpGet("{id:int}/history")]
    public IActionResult LayLichSu(int id)
    {
        if (TaiDeThi(id) == null) return NotFound(new { message = "Không tìm thấy đề thi" });
        return Ok(_deThi.LayLichSu(id));
    }

    // ===== KIỂM TRA TÍNH HỢP LỆ =====
    // POST (không phải GET) vì mỗi lần kiểm tra được ghi vào lịch sử
    [HttpPost("{id:int}/validate")]
    public IActionResult KiemTra(int id)
    {
        var deThi = TaiDeThi(id, true);
        if (deThi == null) return NotFound(new { message = "Không tìm thấy đề thi" });

        var danhSach = QuyTrinhDeThi.KiemTraTruocKhiIn(deThi);
        bool hopLe = danhSach.All(i => i.Dat);

        string tomTat = hopLe
            ? "Kiểm tra hợp lệ: ĐẠT"
            : "Kiểm tra hợp lệ: KHÔNG ĐẠT - " + string.Join("; ", danhSach.Where(i => !i.Dat).Select(i => $"{i.Ten}: {i.ThongBao}"));
        _deThi.ThemLichSu(id, HanhDongDeThi.KiemTra, deThi.TrangThai, MaNguoiDungHienTai, tomTat);

        return Ok(new { examId = id, code = deThi.Ma, status = deThi.TrangThai, isValid = hopLe, items = danhSach });
    }

    // ===== XÁC NHẬN ĐỦ ĐIỀU KIỆN IN =====
    [HttpPost("{id:int}/ready")]
    public IActionResult XacNhanSanSang(int id)
    {
        var deThi = TaiDeThi(id, true);
        if (deThi == null) return NotFound(new { message = "Không tìm thấy đề thi" });

        if (deThi.TrangThai != TrangThaiDeThi.DaDuyet)
            return BadRequest(new { message = "Đề đã được xác nhận đủ điều kiện in trước đó" });

        // Kiểm tra lại trên máy chủ, không tin vào lần gọi /validate trước đó
        var danhSach = QuyTrinhDeThi.KiemTraTruocKhiIn(deThi);
        if (danhSach.Any(i => !i.Dat))
            return BadRequest(new { message = "Đề chưa đủ điều kiện in", items = danhSach });

        bool thanhCong = _deThi.DoiTrangThai(id, deThi.PhienBan, TrangThaiDeThi.DaDuyet, TrangThaiDeThi.SanSangIn,
            HanhDongDeThi.SanSangIn, MaNguoiDungHienTai, "Đã kiểm tra hợp lệ, đủ điều kiện in");
        if (!thanhCong)
            return Conflict(new { message = "Trạng thái đề vừa bị thay đổi, hãy tải lại rồi thử lại" });

        return Ok(new { message = "Đề đã sẵn sàng để in", status = TrangThaiDeThi.SanSangIn });
    }

    // ===== IN / XUẤT PDF =====
    // GET /api/printing/1/pdf?copies=3&outputType=PDF     (tải file về)
    // GET /api/printing/1/pdf?copies=3&outputType=Print   (mở trong trình duyệt để in)
    [HttpGet("{id:int}/pdf")]
    public IActionResult LayPdf(int id, [FromQuery(Name = "copies")] int soBan = 1, [FromQuery(Name = "outputType")] string loaiDauRa = "PDF")
    {
        if (soBan < 1 || soBan > 500)
            return BadRequest(new { message = "Số bản phải từ 1 đến 500" });
        if (loaiDauRa != "PDF" && loaiDauRa != "Print")
            return BadRequest(new { message = "Kiểu xuất phải là PDF hoặc Print" });

        var deThi = TaiDeThi(id, true);
        if (deThi == null) return NotFound(new { message = "Không tìm thấy đề thi" });

        if (deThi.TrangThai != TrangThaiDeThi.SanSangIn && deThi.TrangThai != TrangThaiDeThi.DaIn)
            return BadRequest(new { message = "Chỉ in hoặc xuất PDF được đề đã xác nhận đủ điều kiện in" });

        // Tạo PDF trước, thành công mới ghi nhật ký (lỗi tạo PDF thì không bị tính là đã in)
        byte[] duLieuByte;
        try
        {
            duLieuByte = _pdf.TaoPdfDeThi(deThi);
        }
        catch (Exception ngoaiLe)
        {
            return StatusCode(500, new
            {
                message = "LỖI TẠO PDF: " + ngoaiLe.GetType().Name + " - " + ngoaiLe.Message
                + (ngoaiLe.InnerException != null ? " | " + ngoaiLe.InnerException.Message : "")
            });
        }

        try
        {
            _deThi.GhiNhanIn(id, deThi.TrangThai, MaNguoiDungHienTai, soBan, loaiDauRa);
        }
        catch (Exception ngoaiLe)
        {
            return StatusCode(500, new { message = "LỖI GHI NHẬT KÝ IN: " + ngoaiLe.GetType().Name + " - " + ngoaiLe.Message });
        }

        _ghiNhatKy.Ghi(loaiDauRa == "Print" ? "PrintExam" : "ExportPdf", "Exam", id, $"{deThi.Ma}: {soBan} bản");

        string tenTep = $"{deThi.Ma}.pdf";
        if (loaiDauRa == "Print")
        {
            Response.Headers["Content-Disposition"] = $"inline; filename=\"{tenTep}\"";
            return File(duLieuByte, "application/pdf");
        }
        return File(duLieuByte, "application/pdf", tenTep);
    }

    // Chỉ trả về đề thuộc nhóm Khảo thí được xem
    private DeThi? TaiDeThi(int id, bool kemCauHoi = false)
    {
        var deThi = _deThi.LayTheoId(id, kemCauHoi);
        return deThi != null && TrangThaiHienThi.Contains(deThi.TrangThai) ? deThi : null;
    }
}