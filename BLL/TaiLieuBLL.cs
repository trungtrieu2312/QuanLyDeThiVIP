namespace QuanLyDeThiVIP.BLL;

public sealed class TaiLieuBLL(
    DeThiDAL deThiDAL,
    MonHocDAL monHocDAL,
    DotThiDAL dotThiDAL,
    NguoiDungDAL nguoiDungDAL,
    BoMonDAL boMonDAL,
    KhoPdf kho,
    GhiNhatKy nhatKy,
    IPhienLamViec phienWeb)
{
    private int MaToi => int.Parse(phienWeb.User.FindFirst("sub")!.Value);

    public async Task<KetQua> TaiLen(YeuCauPdfDTO mau)
    {
        var giaoVien = nguoiDungDAL.LayTheoId(MaToi)!;
        if (giaoVien.MaBoMon is not int maBoMon || boMonDAL.LayTheoId(maBoMon) is not { DangHoatDong: true } donVi
            || monHocDAL.LayTheoId(mau.Mon) is not { DangHoatDong: true } monHoc || monHoc.MaBoMon != maBoMon)
            return KetQua.TuChoi();
        if (dotThiDAL.LayTheoId(mau.Dot) is not { DaDong: false } || !LoaiDeThi.TatCa.Contains(mau.Loai)
            || mau.Diem != decimal.Round(mau.Diem, 2))
            return KetQua.KhongHopLe(new { message = "Kiểm tra lại đợt thi, loại đề và tổng điểm." });

        var de = new DeThiDTO { NguoiTao = MaToi };
        if (mau.Id is int id)
        {
            var cu = deThiDAL.LayTheoId(id);
            if (cu == null || cu.NguoiTao != MaToi || cu.MaBoMon != maBoMon) return KetQua.KhongTimThay();
            if (cu.BanPdf == 0 || !QuyTrinhDeThi.CoTheGiaoVienSua(cu.TrangThai) || cu.PhienBan != mau.PhienBan)
                return KetQua.XungDot(new { message = "Đề không thể sửa hoặc đã thay đổi. Hãy mở lại bản mới nhất." });
            de = cu;
        }
        de.TieuDe = mau.TieuDe.Trim();
        de.MaMonHoc = mau.Mon;
        de.MaDotThi = mau.Dot;
        de.KieuDe = mau.Loai;
        de.SoPhut = mau.Phut;
        de.TongDiem = mau.Diem;
        de.GhiChu = mau.GhiChu?.Trim();

        BanPdfDTO ban;
        try { ban = await kho.Luu(mau.De, mau.DapAn, donVi.MaKhoa, maBoMon, MaToi, de.BanPdf + 1, de.TieuDe); }
        catch (InvalidDataException loi) { return KetQua.KhongHopLe(new { message = loi.Message }); }
        var ketQua = mau.Id == null ? deThiDAL.Them(de, [], ban) : deThiDAL.CapNhat(de, [], MaToi, ban);
        if (ketQua == null)
        {
            kho.HuyBanTam(ban);
            return KetQua.XungDot(new { message = "Đề đã thay đổi ở tab khác." });
        }
        nhatKy.Ghi("TaiLenPdf", "Exam", ketQua.Id, $"V{ban.SoBan}");
        return KetQua.ThanhCong(ketQua);
    }

    // Chỉ chủ đề được xem bản chưa gửi. Khảo thí xem đề, không nhận tệp đáp án.
    private IEnumerable<BanPdfDTO> DuocXem(int id)
    {
        var de = deThiDAL.LayTheoId(id);
        if (de == null || de.BanPdf == 0) return [];
        if (phienWeb.User.IsInRole(VaiTroHeThong.GiaoVien))
            return de.NguoiTao == MaToi ? deThiDAL.CacBan(id) : [];
        if (de.TrangThai == TrangThaiDeThi.Nhap) return [];
        if (phienWeb.User.IsInRole(VaiTroHeThong.TruongBoMon) && nguoiDungDAL.LayTheoId(MaToi)?.MaBoMon == de.MaBoMon
            && boMonDAL.LayTheoId(de.MaBoMon)?.MaTruongBoMon == MaToi)
            return deThiDAL.CacBan(id).Where(b => b.LucGui != null);
        if (phienWeb.User.IsInRole(VaiTroHeThong.KhaoThi))
            return deThiDAL.CacBan(id).Where(b => b.LucGui != null && b.SoBan == (de.BanDuyet ?? de.BanPdf));
        return [];
    }

    public KetQua DanhSach(int id) => KetQua.ThanhCong(DuocXem(id).Select(b => new
    {
        b.SoBan,
        b.TieuDe,
        b.LucTao,
        b.LucGui,
        coDapAn = b.CoDapAn && !phienWeb.User.IsInRole(VaiTroHeThong.KhaoThi)
    }));

    public KetQua Xem(int id, int ban, bool dapAn = false)
    {
        if (dapAn && phienWeb.User.IsInRole(VaiTroHeThong.KhaoThi)) return KetQua.TuChoi();
        var taiLieu = DuocXem(id).FirstOrDefault(b => b.SoBan == ban);
        if (taiLieu == null) return KetQua.KhongTimThay();
        var tep = kho.Doc(taiLieu, dapAn);
        if (tep == null) return KetQua.KhongTimThay(new { message = "Tệp không tồn tại hoặc không khớp bản đã lưu." });
        nhatKy.Ghi(dapAn ? "XemDapAn" : "XemPdf", "Exam", id, $"V{ban}");
        return KetQua.Pdf(tep);
    }
}
