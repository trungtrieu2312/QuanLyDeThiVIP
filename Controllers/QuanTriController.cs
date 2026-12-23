using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;

namespace QuanLyDeThiAPI.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = VaiTroHeThong.QuanTriVien)]   // cả controller chỉ Admin được vào
public class QuanTriController : ControllerBase
{
    private readonly DeThiRepository _deThi;
    private readonly NhatKyHoatDongRepository _nhatKy;
    private readonly ThongKeRepository _thongKe;

    public QuanTriController(DeThiRepository danhSachDeThi, NhatKyHoatDongRepository cacNhatKy, ThongKeRepository thongKe)
    {
        _deThi = danhSachDeThi;
        _nhatKy = cacNhatKy;
        _thongKe = thongKe;
    }

    // ===== XEM TOÀN BỘ ĐỀ THI (chỉ xem, không sửa) =====
    // GET /api/admin/exams?keyword=c#&departmentId=1&subjectId=1&examPeriodId=1&status=Pending&createdBy=2
    [HttpGet("exams")]
    public IActionResult LayDanhSachDeThi([FromQuery(Name = "keyword")] string? tuKhoa, [FromQuery(Name = "subjectId")] int? maMonHoc,
        [FromQuery(Name = "examPeriodId")] int? maDotThi, [FromQuery(Name = "status")] string? trangThai,
        [FromQuery(Name = "departmentId")] int? maBoMon, [FromQuery(Name = "createdBy")] int? nguoiTao)
    {
        return Ok(_deThi.TimKiem(nguoiTao, tuKhoa, maMonHoc, maDotThi, trangThai, maBoMon: maBoMon));
    }

    [HttpGet("exams/{id:int}")]
    public IActionResult LayDeThi(int id)
    {
        var deThi = _deThi.LayTheoId(id);
        return deThi == null ? NotFound(new { message = "Không tìm thấy đề thi" }) : Ok(deThi);
    }

    [HttpGet("exams/{id:int}/history")]
    public IActionResult LayLichSuDeThi(int id)
    {
        if (_deThi.LayTheoId(id) == null) return NotFound(new { message = "Không tìm thấy đề thi" });
        return Ok(_deThi.LayLichSu(id));
    }

    // ===== LỊCH SỬ XỬ LÝ TOÀN HỆ THỐNG =====
    // GET /api/admin/history?userId=3&action=Reject&status=NeedsRevision&from=2026-11-01&to=2026-11-30&page=1&pageSize=20
    [HttpGet("history")]
    public IActionResult LayLichSu([FromQuery(Name = "examId")] int? maDeThi, [FromQuery(Name = "userId")] int? maNguoiDung,
        [FromQuery(Name = "action")] string? hanhDong, [FromQuery(Name = "status")] string? trangThai,
        [FromQuery(Name = "from")] DateTime? tu, [FromQuery(Name = "to")] DateTime? den,
        [FromQuery(Name = "page")] int trang = 1, [FromQuery(Name = "pageSize")] int kichThuocTrang = 20)
    {
        if (tu.HasValue && den.HasValue && tu > den)
            return BadRequest(new { message = "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc" });

        return Ok(_deThi.TimLichSu(maDeThi, maNguoiDung, hanhDong, trangThai, tu, den, trang, kichThuocTrang));
    }

    // ===== NHẬT KÝ HOẠT ĐỘNG =====
    // GET /api/admin/logs?userId=1&action=Login&keyword=admin&from=2026-11-01&to=2026-11-30&page=1&pageSize=20
    [HttpGet("logs")]
    public IActionResult LayNhatKy([FromQuery(Name = "userId")] int? maNguoiDung, [FromQuery(Name = "action")] string? hanhDong,
        [FromQuery(Name = "keyword")] string? tuKhoa, [FromQuery(Name = "from")] DateTime? tu, [FromQuery(Name = "to")] DateTime? den,
        [FromQuery(Name = "page")] int trang = 1, [FromQuery(Name = "pageSize")] int kichThuocTrang = 20, bool dangNhap = false, string? ketQua = null)
    {
        if (tu.HasValue && den.HasValue && tu > den)
            return BadRequest(new { message = "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc" });

        return Ok(_nhatKy.TimKiem(maNguoiDung, hanhDong, tuKhoa, tu, den, trang, kichThuocTrang, dangNhap, ketQua));
    }

    // Các loại hành động đã có trong nhật ký (để làm ô chọn lọc)
    [HttpGet("logs/actions")]
    public IActionResult LayHanhDongNhatKy()
    {
        return Ok(_nhatKy.LayHanhDong());
    }

    // ===== THỐNG KÊ TỔNG QUAN =====
    [HttpGet("stats")]
    public IActionResult LayThongKe()
    {
        return Ok(_thongKe.LayThongKe());
    }
}