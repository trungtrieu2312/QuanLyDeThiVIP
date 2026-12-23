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
    private readonly KhoPdf _kho;
    private readonly DeThiRepository _deThi;
    private readonly BoMonRepository _boMon;
    private readonly NguoiDungRepository _nguoiDung;

    public DuyetDeController(KhoPdf kho, DeThiRepository danhSachDeThi, BoMonRepository danhSachBoMon, NguoiDungRepository danhSachNguoiDung)
    {
        _kho = kho;
        _deThi = danhSachDeThi;
        _boMon = danhSachBoMon;
        _nguoiDung = danhSachNguoiDung;
    }

    private int MaNguoiDungHienTai => int.Parse(User.FindFirst("sub")!.Value);

    // ===== DANH SÁCH ĐỀ CỦA BỘ MÔN (không gồm đề Nháp) =====
    // GET /api/reviews?status=Pending&keyword=c#&subjectId=1&examPeriodId=1
    [HttpGet]
    public IActionResult LayTatCa([FromQuery(Name = "keyword")] string? tuKhoa, [FromQuery(Name = "subjectId")] int? maMonHoc,
        [FromQuery(Name = "examPeriodId")] int? maDotThi, [FromQuery(Name = "status")] string? trangThai)
    {
        var toi = _nguoiDung.LayTheoId(MaNguoiDungHienTai);
        if (toi?.MaBoMon == null || _boMon.LayTheoId(toi.MaBoMon.Value)?.MaTruongBoMon != toi.Id)
            return BadRequest(new { message = "Tài khoản chưa được phân công phụ trách bộ môn" });

        var danhSach = _deThi.TimKiem(null, tuKhoa, maMonHoc, maDotThi, trangThai,
            maBoMon: toi.MaBoMon, boQuaNhap: true);
        return Ok(danhSach);
    }

    // ===== XEM VÀ ĐÁNH GIÁ ĐỀ =====
    // Trả về đề đầy đủ (kèm đáp án đúng) và bảng thống kê để đánh giá cấu trúc, mức độ
    [HttpGet("{id:int}")]
    public IActionResult LayTheoId(int id)
    {
        var (deThi, _, loi) = TaiDeThi(id, true);
        if (loi != null) return loi;

        var tomTat = new
        {
            questionCount = deThi!.CacCauHoi.Count,
            sumOfQuestionScores = deThi.CacCauHoi.Sum(cauHoi => cauHoi.Diem),
            examTotalScore = deThi.TongDiem,
            byType = deThi.CacCauHoi.GroupBy(cauHoi => cauHoi.KieuCauHoi).ToDictionary(g => g.Key, g => g.Count()),
            byDifficulty = deThi.CacCauHoi.GroupBy(cauHoi => cauHoi.DoKho).ToDictionary(g => g.Key, g => g.Count()),
            contentWarnings = QuyTrinhDeThi.KiemTraNoiDung(deThi)   // rỗng = không có cảnh báo
        };

        return Ok(new { exam = deThi, summary = tomTat });
    }

    // Lịch sử xử lý của MỘT đề
    [HttpGet("{id:int}/history")]
    public IActionResult LayLichSuDeThi(int id)
    {
        var (_, _, loi) = TaiDeThi(id);
        if (loi != null) return loi;
        return Ok(_deThi.LayLichSu(id));
    }

    // ===== XEM LỊCH SỬ XỬ LÝ: các đề đã duyệt / trả về của cả bộ môn =====
    [HttpGet("history")]
    public IActionResult LayDaXuLy()
    {
        var toi = _nguoiDung.LayTheoId(MaNguoiDungHienTai);
        if (toi?.MaBoMon == null || _boMon.LayTheoId(toi.MaBoMon.Value)?.MaTruongBoMon != toi.Id)
            return BadRequest(new { message = "Tài khoản chưa được phân công phụ trách bộ môn" });

        return Ok(_deThi.LayDaXuLyTheoBoMon(toi.MaBoMon.Value));
    }

    // ===== DUYỆT ĐỀ =====
    [HttpPost("{id:int}/approve")]
    public IActionResult Duyet(int id, YeuCauDuyet yeuCau)
    {
        return XuLyDuyet(id, yeuCau.PhienBan, TrangThaiDeThi.DaDuyet, HanhDongDeThi.Duyet,
            string.IsNullOrWhiteSpace(yeuCau.NhanXet) ? null : yeuCau.NhanXet.Trim(),
            "Đã duyệt đề thi");
    }

    // ===== YÊU CẦU CHỈNH SỬA (bắt buộc có nhận xét) =====
    [HttpPost("{id:int}/reject")]
    public IActionResult TuChoi(int id, YeuCauTuChoi yeuCau)
    {
        return XuLyDuyet(id, yeuCau.PhienBan, TrangThaiDeThi.CanSua, HanhDongDeThi.TuChoi,
            yeuCau.NhanXet.Trim(), "Đã yêu cầu giáo viên chỉnh sửa");
    }

    // ===== HÀM PHỤ =====

    // Duyệt và trả về dùng chung một luồng, chỉ khác trạng thái đích
    private IActionResult XuLyDuyet(int id, int? phienBan, string trangThaiMoi, string hanhDong, string? nhanXet, string thongBaoThanhCong)
    {
        var (deThi, toi, loi) = TaiDeThi(id);
        if (loi != null) return loi;

        var boMon = _boMon.LayTheoId(toi!.MaBoMon!.Value);
        if (boMon?.MaTruongBoMon != toi.Id)
            return StatusCode(403, new { message = "Chỉ Trưởng bộ môn được gán cho bộ môn này mới được duyệt đề, hãy liên hệ Admin" });

        if (deThi!.TrangThai != TrangThaiDeThi.ChoDuyet)
            return BadRequest(new { message = "Chỉ xử lý được đề đang ở trạng thái Chờ duyệt" });

        if (deThi.NguoiTao == toi.Id) return Forbid();
        if (phienBan != deThi.PhienBan)
            return Conflict(new { message = "Phiên bản đã thay đổi. Hãy mở lại đề trước khi duyệt." });
        if (deThi.BanPdf > 0)
        {
            var ban = _deThi.CacBan(id).FirstOrDefault(b => b.SoBan == deThi.BanPdf && b.LucGui != null);
            if (trangThaiMoi == TrangThaiDeThi.DaDuyet &&
                (ban == null || _kho.Doc(ban) == null || (ban.CoDapAn && _kho.Doc(ban, true) == null)))
                return Conflict(new { message = "Tệp bị thiếu hoặc không khớp với bản gửi duyệt." });
        }

        bool thanhCong = _deThi.DoiTrangThai(id, deThi.PhienBan, TrangThaiDeThi.ChoDuyet, trangThaiMoi, hanhDong, toi.Id, nhanXet);
        if (!thanhCong)
            return Conflict(new { message = "Trạng thái đề vừa bị thay đổi, hãy tải lại rồi thử lại" });

        return Ok(new { message = thongBaoThanhCong, status = trangThaiMoi });
    }

    // Lấy đề và bảo đảm đề thuộc bộ môn của người đang đăng nhập
    private (DeThi? deThi, NguoiDung? toi, IActionResult? loi) TaiDeThi(int id, bool kemCauHoi = false)
    {
        var toi = _nguoiDung.LayTheoId(MaNguoiDungHienTai);
        if (toi?.MaBoMon == null || _boMon.LayTheoId(toi.MaBoMon.Value)?.MaTruongBoMon != toi.Id)
            return (null, null, BadRequest(new { message = "Tài khoản chưa được phân công phụ trách bộ môn" }));

        var deThi = _deThi.LayTheoId(id, kemCauHoi);

        // Đề không tồn tại, đề Nháp, hoặc đề của bộ môn khác: đều trả "không tìm thấy"
        // để người dùng không dò ra được đề của bộ môn khác có tồn tại hay không
        if (deThi == null || deThi.TrangThai == TrangThaiDeThi.Nhap || deThi.MaBoMon != toi.MaBoMon)
            return (null, null, NotFound(new { message = "Không tìm thấy đề thi" }));

        return (deThi, toi, null);
    }
}