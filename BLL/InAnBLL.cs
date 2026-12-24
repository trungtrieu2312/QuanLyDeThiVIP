namespace QuanLyDeThiVIP.BLL;

public sealed class InAnBLL(
    KhoPdf _kho,
    DeThiDAL _deThiDAL,
    DichVuXuatPdf _pdf,
    GhiNhatKy _ghiNhatKy,
    IPhienLamViec phienWeb,
    InNangCao inNangCao,
    TronDeBLL tronDeBLL,
    ILogger<InAnBLL> log)
{
    private static readonly string[] TrangThaiHienThi =
        { TrangThaiDeThi.DaDuyet, TrangThaiDeThi.SanSangIn, TrangThaiDeThi.DaIn };

    private int MaNguoiDungHienTai => int.Parse(phienWeb.User.FindFirst("sub")!.Value);

    // ===== TRA CỨU ĐỀ ĐÃ GỬI =====
    public KetQua TimKiem(string? tuKhoa, int? maMonHoc,
        int? maDotThi, string? trangThai,
        string? namHoc, int? hocKy, int? maKhoa, int? maBoMon, int? giaoVien)
    {
        var danhSach = _deThiDAL.TimKiem(giaoVien, tuKhoa, maMonHoc, maDotThi, trangThai, maBoMon, true, namHoc, hocKy, maKhoa);
        return KetQua.ThanhCong(danhSach);
    }

    public KetQua LayTheoId(int id)
    {
        var deThi = TaiDeThi(id, true);
        if (deThi != null)
            foreach (var cau in deThi.CacCauHoi)
                foreach (var dapAn in cau.CacDapAn) dapAn.Dung = false;
        return deThi == null ? KetQua.KhongTimThay(new { message = "Không tìm thấy đề thi" }) : KetQua.ThanhCong(deThi);
    }

    public KetQua LayLichSu(int id)
    {
        if (TaiDeThi(id) == null) return KetQua.KhongTimThay(new { message = "Không tìm thấy đề thi" });
        return KetQua.ThanhCong(_deThiDAL.LayLichSu(id));
    }

    // ===== KIỂM TRA TÍNH HỢP LỆ =====
    public KetQua KiemTra(int id)
    {
        var deThi = TaiDeThi(id, true);
        if (deThi == null) return KetQua.KhongTimThay(new { message = "Không tìm thấy đề thi" });

        if (!TrangThaiHienThi.Contains(deThi.TrangThai)) return KetQua.TuChoi();
        var danhSach = KiemTraIn(deThi);
        bool hopLe = danhSach.All(i => i.Dat);

        string tomTat = hopLe
            ? "Kiểm tra hợp lệ: ĐẠT"
            : "Kiểm tra hợp lệ: KHÔNG ĐẠT - " + string.Join("; ", danhSach.Where(i => !i.Dat).Select(i => $"{i.Ten}: {i.ThongBao}"));
        _deThiDAL.ThemLichSu(id, HanhDongDeThi.KiemTra, deThi.TrangThai, MaNguoiDungHienTai, tomTat);

        return KetQua.ThanhCong(new { examId = id, code = deThi.Ma, status = deThi.TrangThai, isValid = hopLe, items = danhSach });
    }

    // ===== XÁC NHẬN ĐỦ ĐIỀU KIỆN IN =====
    public KetQua XacNhanSanSang(int id)
    {
        var deThi = TaiDeThi(id, true);
        if (deThi == null) return KetQua.KhongTimThay(new { message = "Không tìm thấy đề thi" });

        if (deThi.TrangThai != TrangThaiDeThi.DaDuyet)
            return KetQua.KhongHopLe(new { message = "Đề đã được xác nhận đủ điều kiện in trước đó" });

        // Kiểm tra lại trên máy chủ, không tin vào lần gọi /validate trước đó
        if (!TrangThaiHienThi.Contains(deThi.TrangThai)) return KetQua.TuChoi();
        var danhSach = KiemTraIn(deThi);
        if (danhSach.Any(i => !i.Dat))
            return KetQua.KhongHopLe(new { message = "Đề chưa đủ điều kiện in", items = danhSach });

        bool thanhCong = _deThiDAL.DoiTrangThai(id, deThi.PhienBan, TrangThaiDeThi.DaDuyet, TrangThaiDeThi.SanSangIn,
            HanhDongDeThi.SanSangIn, MaNguoiDungHienTai, "Đã kiểm tra hợp lệ, đủ điều kiện in");
        if (!thanhCong)
            return KetQua.XungDot(new { message = "Trạng thái đề vừa bị thay đổi, hãy tải lại rồi thử lại" });

        return KetQua.ThanhCong(new { message = "Đề đã sẵn sàng để in", status = TrangThaiDeThi.SanSangIn });
    }

    // ===== IN / XUẤT PDF =====
    public async Task<KetQua> LayPdf(int id, int soBan = 1, string loaiDauRa = "PDF", string? lyDo = null, int? ma = null, CancellationToken huy = default)
    {
        if (soBan < 1 || soBan > 500)
            return KetQua.KhongHopLe(new { message = "Số bản phải từ 1 đến 500" });
        if (loaiDauRa != "PDF" && loaiDauRa != "Print")
            return KetQua.KhongHopLe(new { message = "Kiểu xuất phải là PDF hoặc Print" });

        var deThi = TaiDeThi(id, true);
        if (deThi == null) return KetQua.KhongTimThay(new { message = "Không tìm thấy đề thi" });

        if (deThi.TrangThai != TrangThaiDeThi.SanSangIn && deThi.TrangThai != TrangThaiDeThi.DaIn)
            return KetQua.KhongHopLe(new { message = "Chỉ in hoặc xuất PDF được đề đã xác nhận đủ điều kiện in" });

        if (ma.HasValue && !tronDeBLL.ApDung(deThi, ma.Value)) return KetQua.KhongTimThay();
        lyDo = lyDo?.Trim();
        if (lyDo?.Length > 300 || (deThi.TrangThai == TrangThaiDeThi.DaIn && string.IsNullOrWhiteSpace(lyDo)))
            return KetQua.KhongHopLe(new { message = "Hãy nhập lý do in lại, tối đa 300 ký tự." });
        // Tạo PDF trước, thành công mới ghi nhật ký (lỗi tạo PDF thì không bị tính là đã in)
        byte[] duLieuByte;
        try
        {
            if (deThi.BanPdf > 0)
            {
                var tep = BanDaDuyet(deThi);
                if (tep == null) return KetQua.XungDot(new { message = "Tệp đã duyệt bị thiếu hoặc không khớp." });
                duLieuByte = tep;
            }
            else if (deThi.CacCauHoi.Any(c => NoiDungDe.NangCao(c.NoiDung) || c.CacDapAn.Any(a => NoiDungDe.NangCao(a.NoiDung))))
                duLieuByte = await inNangCao.TaoPdf(deThi, huy);
            else duLieuByte = _pdf.TaoPdfDeThi(deThi);
        }
        catch (Exception loi)
        {
            log.LogError(loi, "Không tạo được PDF đề {MaDe}", id);
            return KetQua.Loi(new { message = "Không tạo được tệp in." });
        }

        try
        {
            string? ghiChu = ma == null ? lyDo : $"Mã {ma} · {lyDo}".Trim();
            _deThiDAL.GhiNhanIn(id, deThi.TrangThai, MaNguoiDungHienTai, soBan, loaiDauRa, deThi.BanDuyet,
                ghiChu?.Length > 300 ? ghiChu[..300] : ghiChu);
        }
        catch (InvalidOperationException)
        {
            return KetQua.XungDot(new { message = "Trạng thái in đã thay đổi, hãy tải lại." });
        }
        catch (Exception)
        {
            return KetQua.Loi(new { message = "Không ghi được nhật ký in." });
        }

        _ghiNhatKy.Ghi(loaiDauRa == "Print" ? "PrintExam" : "ExportPdf", "Exam", id, $"{deThi.Ma}: {soBan} bản");

        string tenTep = $"{deThi.Ma}.pdf";
        if (loaiDauRa == "Print")
        {
            return KetQua.Pdf(duLieuByte, tenTep, true);
        }
        return KetQua.Pdf(duLieuByte, tenTep);
    }

    private byte[]? BanDaDuyet(DeThiDTO de)
    {
        if (de.BanDuyet != de.BanPdf) return null;
        return _kho.Doc(_deThiDAL.CacBan(de.Id).FirstOrDefault(b => b.SoBan == de.BanDuyet && b.LucGui != null));
    }

    private List<MucKiemTraDTO> KiemTraIn(DeThiDTO de)
    {
        var ketQua = QuyTrinhDeThi.KiemTraTruocKhiIn(de);
        if (de.BanPdf > 0)
        {
            var dat = BanDaDuyet(de) != null;
            ketQua[^1] = new MucKiemTraDTO("Toàn vẹn PDF", dat, dat ? $"Đúng bản V{de.BanPdf} đã duyệt" : "Tệp bị thiếu hoặc đã thay đổi");
        }
        return ketQua;
    }

    private DeThiDTO? TaiDeThi(int id, bool kemCauHoi = false)
    {
        var deThi = _deThiDAL.LayTheoId(id, kemCauHoi);
        if (deThi != null)
            foreach (var cau in deThi.CacCauHoi) cau.HuongDanCham = null;
        return deThi != null && deThi.TrangThai != TrangThaiDeThi.Nhap ? deThi : null;
    }
}
