namespace QuanLyDeThiVIP.BLL;

public sealed class TaiLieuBLL(
    DeThiDAL deThiDAL,
    NguoiDungDAL nguoiDungDAL,
    BoMonDAL boMonDAL,
    KhoPdf kho,
    GhiNhatKy nhatKy,
    IPhienLamViec phienWeb)
{
    private int MaToi => int.Parse(phienWeb.User.FindFirst("sub")!.Value);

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
