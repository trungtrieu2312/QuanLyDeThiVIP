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
    private readonly SoanDeService _soan;
    private readonly DeThiRepository _deThi;
    private readonly MonHocRepository _monHoc;
    private readonly DotThiRepository _dotThi;
    private readonly BoMonRepository _boMon;
    private readonly NguoiDungRepository _nguoiDung;

    public DeThiController(SoanDeService soan, DeThiRepository deThi, MonHocRepository monHoc,
        DotThiRepository dotThi, BoMonRepository boMon, NguoiDungRepository nguoiDung)
    {
        _soan = soan;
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
    public IActionResult LayDeCuaToi([FromQuery(Name = "keyword")] string? tuKhoa, [FromQuery(Name = "subjectId")] int? maMonHoc,
        [FromQuery(Name = "examPeriodId")] int? maDotThi, [FromQuery(Name = "status")] string? trangThai)
    {
        return Ok(_deThi.TimKiem(MaNguoiDungHienTai, tuKhoa, maMonHoc, maDotThi, trangThai));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult XoaDeNhap(int id, [FromQuery] int phienBan, [FromServices] KhoPdf kho,
        [FromServices] GhiNhatKy nhatKy, [FromServices] ILogger<DeThiController> log)
    {
        if (phienBan < 1) return BadRequest(new { message = "Thiếu phiên bản đề thi." });
        var thuMuc = _deThi.XoaDeNhap(id, MaNguoiDungHienTai, phienBan);
        if (thuMuc == null)
            return Conflict(new { message = "Đề đã thay đổi hoặc không còn là bản nháp của bạn. Hãy kiểm tra lại danh sách." });

        // Chỉ dọn tệp sau khi giao dịch MySQL thành công.
        bool conTep = false;
        foreach (var muc in thuMuc)
        {
            try { kho.XoaBanNhap(muc, MaNguoiDungHienTai); }
            catch (Exception loi) when (loi is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                log.LogError(loi, "Không dọn được PDF đề {Id} trong {ThuMuc}", id, muc);
                conTep = true;
            }
        }
        nhatKy.Ghi("XoaDeNhap", "Exam", id, conTep ? "Cần kiểm tra tệp PDF còn lại" : null);
        if (conTep) return Ok(new { warning = "Đề đã xóa nhưng chưa dọn hết tệp PDF. Hãy báo quản trị viên." });
        return NoContent();
    }

    // Xem chi tiết đề kèm câu hỏi và đáp án
    [HttpGet("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult LayTheoId(int id)
    {
        var (deThi, loi) = TaiDeThiCuaMinh(id, true);
        if (loi != null) return loi;
        return Ok(deThi);
    }

    // Lịch sử xử lý của đề (để đọc nhận xét khi đề bị trả về)
    [HttpGet("{id:int}/history")]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult LayLichSu(int id)
    {
        var (_, loi) = TaiDeThiCuaMinh(id);
        if (loi != null) return loi;
        return Ok(_deThi.LayLichSu(id));
    }

    // ===== GIÁO VIÊN: TẠO ĐỀ =====
    [HttpPost]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult Tao(YeuCauDeThi yeuCau)
    {
        var giaoVien = _nguoiDung.LayTheoId(MaNguoiDungHienTai);
        if (giaoVien?.MaBoMon == null)
            return BadRequest(new { message = "Tài khoản chưa thuộc bộ môn nào, hãy liên hệ Admin" });

        var loi = _soan.KiemTraYeuCau(yeuCau, giaoVien.MaBoMon.Value, null);
        if (loi != null) return BadRequest(new { message = loi });

        var deThi = new DeThi
        {
            TieuDe = yeuCau.TieuDe.Trim(),
            MaMonHoc = yeuCau.MaMonHoc!.Value,
            MaDotThi = yeuCau.MaDotThi,
            NguoiTao = MaNguoiDungHienTai,
            KieuDe = yeuCau.KieuDe,
            SoPhut = yeuCau.SoPhut,
            TongDiem = yeuCau.TongDiem,
            GhiChu = yeuCau.GhiChu?.Trim()
        };

        var daTao = _deThi.Them(deThi, SoanDeService.TaoCauHoi(yeuCau));
        HttpContext.Items["MaDoiTuong"] = daTao.Id;
        return CreatedAtAction(nameof(LayTheoId), new { id = daTao.Id }, daTao);
    }

    // ===== GIÁO VIÊN: SỬA ĐỀ =====
    [HttpPut("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult CapNhat(int id, YeuCauDeThi yeuCau) => Luu(id, yeuCau, null);

    [HttpPost("{id:int}/restore/{so:int}")]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult KhoiPhuc(int id, int so, [FromQuery] int phienBan)
    {
        var (_, loi) = TaiDeThiCuaMinh(id);
        if (loi != null) return loi;
        var cu = _deThi.BanCu(id, so);
        if (cu == null) return NotFound();
        cu.PhienBan = phienBan;
        return Luu(id, cu, so);
    }

    private IActionResult Luu(int id, YeuCauDeThi yeuCau, int? tuBan)
    {
        var (deThi, loiTai) = TaiDeThiCuaMinh(id);
        if (loiTai != null) return loiTai;

        if (deThi!.BanPdf > 0 || yeuCau.PhienBan != deThi.PhienBan)
            return XungDotPhienBan();

        if (!QuyTrinhDeThi.CoTheGiaoVienSua(deThi!.TrangThai))
            return BadRequest(new { message = "Chỉ sửa được đề ở trạng thái Nháp hoặc Yêu cầu chỉnh sửa" });

        var giaoVien = _nguoiDung.LayTheoId(MaNguoiDungHienTai);
        if (giaoVien?.MaBoMon == null)
            return BadRequest(new { message = "Tài khoản chưa thuộc bộ môn nào, hãy liên hệ Admin" });

        if (giaoVien.MaBoMon != deThi.MaBoMon)
            return BadRequest(new { message = "Đề thuộc bộ môn cũ, hãy liên hệ quản trị viên." });
        var loi = _soan.KiemTraYeuCau(yeuCau, giaoVien.MaBoMon.Value, deThi.MaDotThi);
        if (loi != null) return BadRequest(new { message = loi });

        deThi.TieuDe = yeuCau.TieuDe.Trim();
        deThi.MaMonHoc = yeuCau.MaMonHoc!.Value;
        deThi.MaDotThi = yeuCau.MaDotThi;
        deThi.KieuDe = yeuCau.KieuDe;
        deThi.SoPhut = yeuCau.SoPhut;
        deThi.TongDiem = yeuCau.TongDiem;
        deThi.GhiChu = yeuCau.GhiChu?.Trim();

        var daLuu = _deThi.CapNhat(deThi, SoanDeService.TaoCauHoi(yeuCau), MaNguoiDungHienTai, tuBan: tuBan);
        return daLuu == null ? XungDotPhienBan() : Ok(daLuu);
    }

    private IActionResult XungDotPhienBan()
    {
        return Conflict(new { message = "Phiên bản đề đã thay đổi hoặc bị thiếu. Hãy sao chép nội dung cần giữ và tải lại đề mới nhất." });
    }

    // ===== GIÁO VIÊN: GỬI ĐỀ DUYỆT =====
    [HttpPost("{id:int}/submit")]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult GuiDuyet([FromServices] KhoPdf kho, int id, [FromQuery] int? phienBan)
    {
        var (deThi, loiTai) = TaiDeThiCuaMinh(id, true);
        if (loiTai != null) return loiTai;

        if (phienBan != deThi!.PhienBan)
            return XungDotPhienBan();

        if (!QuyTrinhDeThi.CoTheGiaoVienSua(deThi!.TrangThai))
            return BadRequest(new { message = "Chỉ gửi duyệt được đề ở trạng thái Nháp hoặc Yêu cầu chỉnh sửa" });

        if (_nguoiDung.LayTheoId(MaNguoiDungHienTai)?.MaBoMon != deThi.MaBoMon ||
            _monHoc.LayTheoId(deThi.MaMonHoc) is not { DangHoatDong: true } mon || mon.MaBoMon != deThi.MaBoMon ||
            deThi.MaDotThi == null || _dotThi.LayTheoId(deThi.MaDotThi.Value)?.DaDong != false)
            return BadRequest(new { message = "Kiểm tra bộ môn, môn học và chọn đợt thi đang mở." });

        if (deThi.BanPdf > 0)
        {
            var ban = _deThi.CacBan(id).FirstOrDefault(b => b.SoBan == deThi.BanPdf);
            if (ban == null || ban.LucGui != null || kho.Doc(ban) == null || (ban.CoDapAn && kho.Doc(ban, true) == null))
                return BadRequest(new { message = "Hãy tải lên bản PDF mới hợp lệ trước khi gửi." });

        }
        var danhSachLoi = QuyTrinhDeThi.KiemTraNoiDung(deThi);
        if (danhSachLoi.Count > 0)
            return BadRequest(new { message = "Đề chưa đủ điều kiện gửi duyệt", errors = danhSachLoi });

        var boMon = _boMon.LayTheoId(deThi.MaBoMon);
        if (boMon?.MaTruongBoMon == null)
            return BadRequest(new { message = "Bộ môn chưa có Trưởng bộ môn, hãy liên hệ Admin" });

        bool thanhCong = _deThi.DoiTrangThai(id, deThi.PhienBan, deThi.TrangThai, TrangThaiDeThi.ChoDuyet, HanhDongDeThi.GuiDuyet, MaNguoiDungHienTai, deThi.BanPdf > 0 ? $"PDF V{deThi.BanPdf}" : null);
        if (!thanhCong)
            return Conflict(new { message = "Trạng thái đề vừa bị thay đổi, hãy tải lại rồi thử lại" });

        return Ok(new { message = "Đã gửi đề cho Trưởng bộ môn duyệt", status = TrangThaiDeThi.ChoDuyet });
    }

    // ===== HÀM PHỤ =====

    // Lấy đề và bảo đảm đề này do chính người đăng nhập soạn
    private (DeThi? deThi, IActionResult? loi) TaiDeThiCuaMinh(int id, bool kemCauHoi = false)
    {
        var deThi = _deThi.LayTheoId(id, kemCauHoi);
        if (deThi == null)
            return (null, NotFound(new { message = "Không tìm thấy đề thi" }));
        if (deThi.NguoiTao != MaNguoiDungHienTai)
            return (null, StatusCode(403, new { message = "Bạn chỉ được thao tác trên đề do mình soạn" }));
        return (deThi, null);
    }
}
