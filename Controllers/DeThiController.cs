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
    public IActionResult LayDeCuaToi([FromQuery(Name = "keyword")] string? tuKhoa, [FromQuery(Name = "subjectId")] int? maMonHoc,
        [FromQuery(Name = "examPeriodId")] int? maDotThi, [FromQuery(Name = "status")] string? trangThai)
    {
        return Ok(_deThi.TimKiem(MaNguoiDungHienTai, tuKhoa, maMonHoc, maDotThi, trangThai));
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

        var loi = KiemTraYeuCau(yeuCau, giaoVien.MaBoMon.Value, null);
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

        var daTao = _deThi.Them(deThi, TaoCauHoi(yeuCau));
        HttpContext.Items["MaDoiTuong"] = daTao.Id;
        return CreatedAtAction(nameof(LayTheoId), new { id = daTao.Id }, daTao);
    }

    // ===== GIÁO VIÊN: SỬA ĐỀ =====
    [HttpPut("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.GiaoVien)]
    public IActionResult CapNhat(int id, YeuCauDeThi yeuCau)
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
        var loi = KiemTraYeuCau(yeuCau, giaoVien.MaBoMon.Value, deThi.MaDotThi);
        if (loi != null) return BadRequest(new { message = loi });

        deThi.TieuDe = yeuCau.TieuDe.Trim();
        deThi.MaMonHoc = yeuCau.MaMonHoc!.Value;
        deThi.MaDotThi = yeuCau.MaDotThi;
        deThi.KieuDe = yeuCau.KieuDe;
        deThi.SoPhut = yeuCau.SoPhut;
        deThi.TongDiem = yeuCau.TongDiem;
        deThi.GhiChu = yeuCau.GhiChu?.Trim();

        var daLuu = _deThi.CapNhat(deThi, TaoCauHoi(yeuCau), MaNguoiDungHienTai);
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

        if (deThi.BanPdf > 0)
        {
            var ban = _deThi.CacBan(id).FirstOrDefault(b => b.SoBan == deThi.BanPdf);
            if (ban == null || ban.LucGui != null || kho.Doc(ban) == null || (ban.CoDapAn && kho.Doc(ban, true) == null))
                return BadRequest(new { message = "Hãy tải lên bản PDF mới hợp lệ trước khi gửi." });
            if (_nguoiDung.LayTheoId(MaNguoiDungHienTai)?.MaBoMon != deThi.MaBoMon ||
                _monHoc.LayTheoId(deThi.MaMonHoc)?.MaBoMon != deThi.MaBoMon ||
                _dotThi.LayTheoId(deThi.MaDotThi ?? 0)?.DaDong != false)
                return BadRequest(new { message = "Bộ môn hoặc đợt thi không còn phù hợp." });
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

    // Kiểm tra dữ liệu gửi lên (khi lưu nháp chỉ kiểm tra "đúng dạng", việc "đủ điều kiện" để lúc gửi duyệt)
    private string? KiemTraYeuCau(YeuCauDeThi yeuCau, int maBoMonGiaoVien, int? maDotThiHienTai)
    {
        var monHoc = _monHoc.LayTheoId(yeuCau.MaMonHoc!.Value);
        if (monHoc == null || !monHoc.DangHoatDong)
            return "Môn học không tồn tại hoặc đã bị ẩn";
        if (monHoc.MaBoMon != maBoMonGiaoVien)
            return "Bạn chỉ được soạn đề cho môn học thuộc bộ môn của mình";

        if (yeuCau.MaDotThi.HasValue)
        {
            var dotThi = _dotThi.LayTheoId(yeuCau.MaDotThi.Value);
            if (dotThi == null) return "Đợt thi không tồn tại";
            if (dotThi.DaDong && dotThi.Id != maDotThiHienTai) return "Đợt thi đã đóng";
        }

        if (!LoaiDeThi.TatCa.Contains(yeuCau.KieuDe))
            return "Loại đề không hợp lệ (MultipleChoice, Essay hoặc Mixed)";

        long soByte = 0;
        for (int i = 0; i < yeuCau.CacCauHoi.Count; i++)
        {
            var cauHoi = yeuCau.CacCauHoi[i];
            int soThuTu = i + 1;
            foreach (var chu in cauHoi.CacDapAn.Select(a => a.NoiDung).Prepend(cauHoi.NoiDung))
            {
                var noiDung = chu.Trim();
                soByte += System.Text.Encoding.UTF8.GetByteCount(noiDung);
                if (soByte > 3 * 1024 * 1024) return "Nội dung cả đề vượt 3 MB. Vui lòng giảm kích thước ảnh.";
                if (!NoiDungDe.HopLe(noiDung)) return $"Câu {soThuTu}: nội dung hoặc hình ảnh không hợp lệ.";
            }

            if (!LoaiCauHoi.TatCa.Contains(cauHoi.KieuCauHoi))
                return $"Câu {soThuTu}: loại câu hỏi không hợp lệ (MultipleChoice hoặc Essay)";
            if (!DoKho.TatCa.Contains(cauHoi.DoKho))
                return $"Câu {soThuTu}: độ khó không hợp lệ (Easy, Medium hoặc Hard)";
            if (yeuCau.KieuDe == LoaiDeThi.TracNghiem && cauHoi.KieuCauHoi != LoaiCauHoi.TracNghiem)
                return $"Câu {soThuTu}: đề trắc nghiệm chỉ gồm câu trắc nghiệm";
            if (yeuCau.KieuDe == LoaiDeThi.TuLuan && cauHoi.KieuCauHoi != LoaiCauHoi.TuLuan)
                return $"Câu {soThuTu}: đề tự luận chỉ gồm câu tự luận";
            if (cauHoi.KieuCauHoi == LoaiCauHoi.TuLuan && cauHoi.CacDapAn.Count > 0)
                return $"Câu {soThuTu}: câu tự luận không có đáp án";
            if (cauHoi.CacDapAn.Count > 6)
                return $"Câu {soThuTu}: tối đa 6 đáp án";
        }

        return null;
    }

    // Đổi dữ liệu gửi lên thành Model (OrderNo và Label do Repository đánh số)
    private static List<CauHoi> TaoCauHoi(YeuCauDeThi yeuCau)
    {
        return yeuCau.CacCauHoi.Select(cauHoi => new CauHoi
        {
            NoiDung = cauHoi.NoiDung.Trim(),
            KieuCauHoi = cauHoi.KieuCauHoi,
            DoKho = cauHoi.DoKho,
            Diem = cauHoi.Diem,
            CacDapAn = cauHoi.CacDapAn.Select(dapAn => new DapAn
            {
                NoiDung = dapAn.NoiDung.Trim(),
                Dung = dapAn.Dung
            }).ToList()
        }).ToList();
    }
}