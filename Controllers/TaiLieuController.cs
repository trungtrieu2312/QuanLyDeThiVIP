using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Services;

namespace QuanLyDeThiAPI.Controllers;

[ApiController, Route("api/tai-lieu"), Authorize(Roles = "GiaoVien,TruongBoMon,KhaoThi")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class TaiLieuController(DeThiRepository deThi, MonHocRepository mon, DotThiRepository dot, NguoiDungRepository nguoi,
    BoMonRepository boMon, KhoPdf kho, GhiNhatKy nhatKy) : ControllerBase
{
    private int MaToi => int.Parse(User.FindFirst("sub")!.Value);

    [HttpPost, Authorize(Roles = VaiTroHeThong.GiaoVien), RequestSizeLimit(43_000_000)]
    public async Task<IActionResult> TaiLen([FromForm] YeuCauPdf mau)
    {
        var giaoVien = nguoi.LayTheoId(MaToi)!;
        if (giaoVien.MaBoMon is not int maBoMon || boMon.LayTheoId(maBoMon) is not { DangHoatDong: true } donVi
            || mon.LayTheoId(mau.Mon) is not { DangHoatDong: true } monHoc || monHoc.MaBoMon != maBoMon)
            return Forbid();
        if (dot.LayTheoId(mau.Dot) is not { DaDong: false } || !LoaiDeThi.TatCa.Contains(mau.Loai)
            || mau.Diem != decimal.Round(mau.Diem, 2))
            return BadRequest(new { message = "Kiểm tra lại đợt thi, loại đề và tổng điểm." });

        var de = new DeThi { NguoiTao = MaToi };
        if (mau.Id is int id)
        {
            var cu = deThi.LayTheoId(id);
            if (cu == null || cu.NguoiTao != MaToi || cu.MaBoMon != maBoMon) return NotFound();
            if (cu.BanPdf == 0 || !QuyTrinhDeThi.CoTheGiaoVienSua(cu.TrangThai) || cu.PhienBan != mau.PhienBan)
                return Conflict(new { message = "Đề không thể sửa hoặc đã thay đổi. Hãy mở lại bản mới nhất." });
            de = cu;
        }
        de.TieuDe = mau.TieuDe.Trim();
        de.MaMonHoc = mau.Mon;
        de.MaDotThi = mau.Dot;
        de.KieuDe = mau.Loai;
        de.SoPhut = mau.Phut;
        de.TongDiem = mau.Diem;
        de.GhiChu = mau.GhiChu?.Trim();

        BanPdf ban;
        try { ban = await kho.Luu(mau.De, mau.DapAn, donVi.MaKhoa, maBoMon, MaToi, de.BanPdf + 1, de.TieuDe); }
        catch (InvalidDataException loi) { return BadRequest(new { message = loi.Message }); }
        var ketQua = mau.Id == null ? deThi.Them(de, [], ban) : deThi.CapNhat(de, [], MaToi, ban);
        if (ketQua == null)
        {
            kho.HuyBanTam(ban);
            return Conflict(new { message = "Đề đã thay đổi ở tab khác." });
        }
        nhatKy.Ghi("TaiLenPdf", "Exam", ketQua.Id, $"V{ban.SoBan}");
        return Ok(ketQua);
    }

    // Chỉ chủ đề được xem bản chưa gửi. Khảo thí xem đề, không nhận tệp đáp án.
    private IEnumerable<BanPdf> DuocXem(int id)
    {
        var de = deThi.LayTheoId(id);
        if (de == null || de.BanPdf == 0) return [];
        if (User.IsInRole(VaiTroHeThong.GiaoVien))
            return de.NguoiTao == MaToi ? deThi.CacBan(id) : [];
        if (de.TrangThai == TrangThaiDeThi.Nhap) return [];
        if (User.IsInRole(VaiTroHeThong.TruongBoMon) && nguoi.LayTheoId(MaToi)?.MaBoMon == de.MaBoMon
            && boMon.LayTheoId(de.MaBoMon)?.MaTruongBoMon == MaToi)
            return deThi.CacBan(id).Where(b => b.LucGui != null);
        if (User.IsInRole(VaiTroHeThong.KhaoThi))
            return deThi.CacBan(id).Where(b => b.LucGui != null && b.SoBan == (de.BanDuyet ?? de.BanPdf));
        return [];
    }

    [HttpGet("{id:int}")]
    public IActionResult DanhSach(int id) => Ok(DuocXem(id).Select(b => new
    {
        b.SoBan,
        b.TieuDe,
        b.LucTao,
        b.LucGui,
        coDapAn = b.CoDapAn && !User.IsInRole(VaiTroHeThong.KhaoThi)
    }));

    [HttpGet("{id:int}/{ban:int}")]
    public IActionResult Xem(int id, int ban, bool dapAn = false)
    {
        if (dapAn && User.IsInRole(VaiTroHeThong.KhaoThi)) return Forbid();
        var taiLieu = DuocXem(id).FirstOrDefault(b => b.SoBan == ban);
        if (taiLieu == null) return NotFound();
        var tep = kho.Doc(taiLieu, dapAn);
        if (tep == null) return NotFound(new { message = "Tệp không tồn tại hoặc không khớp bản đã lưu." });
        nhatKy.Ghi(dapAn ? "XemDapAn" : "XemPdf", "Exam", id, $"V{ban}");
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(tep, "application/pdf");
    }
}
