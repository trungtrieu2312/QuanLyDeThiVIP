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
    private readonly KhoPdf _kho;
    private static readonly string[] TrangThaiHienThi =
        { TrangThaiDeThi.DaDuyet, TrangThaiDeThi.SanSangIn, TrangThaiDeThi.DaIn };

    private readonly DeThiRepository _deThi;
    private readonly DichVuXuatPdf _pdf;
    private readonly GhiNhatKy _ghiNhatKy;

    public InAnController(KhoPdf kho, DeThiRepository danhSachDeThi, DichVuXuatPdf pdf, GhiNhatKy nhatKy)
    {
        _kho = kho;
        _deThi = danhSachDeThi;
        _pdf = pdf;
        _ghiNhatKy = nhatKy;
    }

    private int MaNguoiDungHienTai => int.Parse(User.FindFirst("sub")!.Value);

    // ===== TRA CỨU ĐỀ ĐÃ GỬI =====
    // GET /api/printing?keyword=c#&subjectId=1&examPeriodId=1&status=Approved
    [HttpGet]
    public IActionResult TimKiem([FromQuery(Name = "keyword")] string? tuKhoa, [FromQuery(Name = "subjectId")] int? maMonHoc,
        [FromQuery(Name = "examPeriodId")] int? maDotThi, [FromQuery(Name = "status")] string? trangThai,
        string? namHoc, int? hocKy, int? maKhoa, int? maBoMon, int? giaoVien)
    {
        var danhSach = _deThi.TimKiem(giaoVien, tuKhoa, maMonHoc, maDotThi, trangThai, maBoMon, true, namHoc, hocKy, maKhoa);
        return Ok(danhSach);
    }

    [HttpGet("{id:int}")]
    public IActionResult LayTheoId(int id)
    {
        var deThi = TaiDeThi(id, true);
        if (deThi != null)
            foreach (var cau in deThi.CacCauHoi)
                foreach (var dapAn in cau.CacDapAn) dapAn.Dung = false;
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

        if (!TrangThaiHienThi.Contains(deThi.TrangThai)) return Forbid();
        var danhSach = KiemTraIn(deThi);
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
        if (!TrangThaiHienThi.Contains(deThi.TrangThai)) return Forbid();
        var danhSach = KiemTraIn(deThi);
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
    public async Task<IActionResult> LayPdf([FromServices] InNangCao inNangCao, int id, [FromQuery(Name = "copies")] int soBan = 1, [FromQuery(Name = "outputType")] string loaiDauRa = "PDF", string? lyDo = null, int? ma = null)
    {
        if (soBan < 1 || soBan > 500)
            return BadRequest(new { message = "Số bản phải từ 1 đến 500" });
        if (loaiDauRa != "PDF" && loaiDauRa != "Print")
            return BadRequest(new { message = "Kiểu xuất phải là PDF hoặc Print" });

        var deThi = TaiDeThi(id, true);
        if (deThi == null) return NotFound(new { message = "Không tìm thấy đề thi" });

        if (deThi.TrangThai != TrangThaiDeThi.SanSangIn && deThi.TrangThai != TrangThaiDeThi.DaIn)
            return BadRequest(new { message = "Chỉ in hoặc xuất PDF được đề đã xác nhận đủ điều kiện in" });

        if (ma.HasValue && !MaDeController.ApDung(HttpContext.RequestServices.GetRequiredService<TroGiupCSDL>(), deThi, ma.Value)) return NotFound();
        lyDo = lyDo?.Trim();
        if (lyDo?.Length > 300 || (deThi.TrangThai == TrangThaiDeThi.DaIn && string.IsNullOrWhiteSpace(lyDo)))
            return BadRequest(new { message = "Hãy nhập lý do in lại, tối đa 300 ký tự." });
        Response.Headers.CacheControl = "private, no-store";
        // Tạo PDF trước, thành công mới ghi nhật ký (lỗi tạo PDF thì không bị tính là đã in)
        byte[] duLieuByte;
        try
        {
            if (deThi.BanPdf > 0)
            {
                var tep = BanDaDuyet(deThi);
                if (tep == null) return Conflict(new { message = "Tệp đã duyệt bị thiếu hoặc không khớp." });
                duLieuByte = tep;
            }
            else if (deThi.CacCauHoi.Any(c => NoiDungDe.NangCao(c.NoiDung) || c.CacDapAn.Any(a => NoiDungDe.NangCao(a.NoiDung))))
                duLieuByte = await inNangCao.TaoPdf(deThi, HttpContext.RequestAborted);
            else duLieuByte = _pdf.TaoPdfDeThi(deThi);
        }
        catch (Exception loi)
        {
            HttpContext.RequestServices.GetRequiredService<ILogger<InAnController>>().LogError(loi, "Không tạo được PDF đề {MaDe}", id);
            return StatusCode(500, new { message = "Không tạo được tệp in." });
        }

        try
        {
            string? ghiChu = ma == null ? lyDo : $"Mã {ma} · {lyDo}".Trim();
            _deThi.GhiNhanIn(id, deThi.TrangThai, MaNguoiDungHienTai, soBan, loaiDauRa, deThi.BanDuyet,
                ghiChu?.Length > 300 ? ghiChu[..300] : ghiChu);
        }
        catch (InvalidOperationException)
        {
            return Conflict(new { message = "Trạng thái in đã thay đổi, hãy tải lại." });
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "Không ghi được nhật ký in." });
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

    private byte[]? BanDaDuyet(DeThi de)
    {
        if (de.BanDuyet != de.BanPdf) return null;
        return _kho.Doc(_deThi.CacBan(de.Id).FirstOrDefault(b => b.SoBan == de.BanDuyet && b.LucGui != null));
    }

    private List<MucKiemTra> KiemTraIn(DeThi de)
    {
        var ketQua = QuyTrinhDeThi.KiemTraTruocKhiIn(de);
        if (de.BanPdf > 0)
        {
            var dat = BanDaDuyet(de) != null;
            ketQua[^1] = new MucKiemTra("Toàn vẹn PDF", dat, dat ? $"Đúng bản V{de.BanPdf} đã duyệt" : "Tệp bị thiếu hoặc đã thay đổi");
        }
        return ketQua;
    }

    private DeThi? TaiDeThi(int id, bool kemCauHoi = false)
    {
        var deThi = _deThi.LayTheoId(id, kemCauHoi);
        return deThi != null && deThi.TrangThai != TrangThaiDeThi.Nhap ? deThi : null;
    }
}
