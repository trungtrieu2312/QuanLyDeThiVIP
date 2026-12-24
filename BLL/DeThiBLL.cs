namespace QuanLyDeThiVIP.BLL;

public sealed class DeThiBLL(
    SoanDeBLL _soanDeBLL,
    DeThiDAL _deThiDAL,
    MonHocDAL _monHocDAL,
    DotThiDAL _dotThiDAL,
    BoMonDAL _boMonDAL,
    NguoiDungDAL _nguoiDungDAL,
    IPhienLamViec phienWeb,
    KhoPdf kho,
    GhiNhatKy nhatKy,
    ILogger<DeThiBLL> log)
{
    private int MaNguoiDungHienTai => int.Parse(phienWeb.User.FindFirst("sub")!.Value);

    // ===== GIÁO VIÊN: TRA CỨU ĐỀ CỦA MÌNH =====
    public KetQua LayDeCuaToi(string? tuKhoa, int? maMonHoc,
        int? maDotThi, string? trangThai)
    {
        return KetQua.ThanhCong(_deThiDAL.TimKiem(MaNguoiDungHienTai, tuKhoa, maMonHoc, maDotThi, trangThai));
    }

    public KetQua XoaDeNhap(int id, int phienBan)
    {
        if (phienBan < 1) return KetQua.KhongHopLe(new { message = "Thiếu phiên bản đề thi." });
        var thuMuc = _deThiDAL.XoaDeNhap(id, MaNguoiDungHienTai, phienBan);
        if (thuMuc == null)
            return KetQua.XungDot(new { message = "Đề đã thay đổi hoặc không còn là bản nháp của bạn. Hãy kiểm tra lại danh sách." });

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
        if (conTep) return KetQua.ThanhCong(new { warning = "Đề đã xóa nhưng chưa dọn hết tệp PDF. Hãy báo quản trị viên." });
        return KetQua.KhongNoiDung();
    }

    // Xem chi tiết đề kèm câu hỏi và đáp án
    public KetQua LayTheoId(int id)
    {
        var (deThi, loi) = TaiDeThiCuaMinh(id, true);
        if (loi != null) return loi;
        return KetQua.ThanhCong(deThi);
    }

    // Lịch sử xử lý của đề (để đọc nhận xét khi đề bị trả về)
    public KetQua LayLichSu(int id)
    {
        var (_, loi) = TaiDeThiCuaMinh(id);
        if (loi != null) return loi;
        return KetQua.ThanhCong(_deThiDAL.LayLichSu(id));
    }

    // ===== GIÁO VIÊN: TẠO ĐỀ =====
    public KetQua Tao(YeuCauDeThiDTO yeuCau)
    {
        var giaoVien = _nguoiDungDAL.LayTheoId(MaNguoiDungHienTai);
        if (giaoVien?.MaBoMon == null)
            return KetQua.KhongHopLe(new { message = "Tài khoản chưa thuộc bộ môn nào, hãy liên hệ Admin" });

        var loi = _soanDeBLL.KiemTraYeuCau(yeuCau, giaoVien.MaBoMon.Value, null);
        if (loi != null) return KetQua.KhongHopLe(new { message = loi });

        var deThi = new DeThiDTO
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

        var daTao = _deThiDAL.Them(deThi, SoanDeBLL.TaoCauHoi(yeuCau));
        return KetQua.DaTao(daTao.Id, daTao);
    }

    // ===== GIÁO VIÊN: SỬA ĐỀ =====
    public KetQua CapNhat(int id, YeuCauDeThiDTO yeuCau) => Luu(id, yeuCau, null);

    public KetQua KhoiPhuc(int id, int so, int phienBan)
    {
        var (_, loi) = TaiDeThiCuaMinh(id);
        if (loi != null) return loi;
        var cu = _deThiDAL.BanCu(id, so);
        if (cu == null) return KetQua.KhongTimThay();
        cu.PhienBan = phienBan;
        return Luu(id, cu, so);
    }

    private KetQua Luu(int id, YeuCauDeThiDTO yeuCau, int? tuBan)
    {
        var (deThi, loiTai) = TaiDeThiCuaMinh(id);
        if (loiTai != null) return loiTai;

        if (deThi!.BanPdf > 0 || yeuCau.PhienBan != deThi.PhienBan)
            return XungDotPhienBan();

        if (!QuyTrinhDeThi.CoTheGiaoVienSua(deThi!.TrangThai))
            return KetQua.KhongHopLe(new { message = "Chỉ sửa được đề ở trạng thái Nháp hoặc Yêu cầu chỉnh sửa" });

        var giaoVien = _nguoiDungDAL.LayTheoId(MaNguoiDungHienTai);
        if (giaoVien?.MaBoMon == null)
            return KetQua.KhongHopLe(new { message = "Tài khoản chưa thuộc bộ môn nào, hãy liên hệ Admin" });

        if (giaoVien.MaBoMon != deThi.MaBoMon)
            return KetQua.KhongHopLe(new { message = "Đề thuộc bộ môn cũ, hãy liên hệ quản trị viên." });
        var loi = _soanDeBLL.KiemTraYeuCau(yeuCau, giaoVien.MaBoMon.Value, deThi.MaDotThi);
        if (loi != null) return KetQua.KhongHopLe(new { message = loi });

        deThi.TieuDe = yeuCau.TieuDe.Trim();
        deThi.MaMonHoc = yeuCau.MaMonHoc!.Value;
        deThi.MaDotThi = yeuCau.MaDotThi;
        deThi.KieuDe = yeuCau.KieuDe;
        deThi.SoPhut = yeuCau.SoPhut;
        deThi.TongDiem = yeuCau.TongDiem;
        deThi.GhiChu = yeuCau.GhiChu?.Trim();

        var daLuu = _deThiDAL.CapNhat(deThi, SoanDeBLL.TaoCauHoi(yeuCau), MaNguoiDungHienTai, tuBan: tuBan);
        return daLuu == null ? XungDotPhienBan() : KetQua.ThanhCong(daLuu);
    }

    private KetQua XungDotPhienBan()
    {
        return KetQua.XungDot(new { message = "Phiên bản đề đã thay đổi hoặc bị thiếu. Hãy sao chép nội dung cần giữ và tải lại đề mới nhất." });
    }

    // ===== GIÁO VIÊN: GỬI ĐỀ DUYỆT =====
    public KetQua GuiDuyet(int id, int? phienBan)
    {
        var (deThi, loiTai) = TaiDeThiCuaMinh(id, true);
        if (loiTai != null) return loiTai;

        if (phienBan != deThi!.PhienBan)
            return XungDotPhienBan();

        if (!QuyTrinhDeThi.CoTheGiaoVienSua(deThi!.TrangThai))
            return KetQua.KhongHopLe(new { message = "Chỉ gửi duyệt được đề ở trạng thái Nháp hoặc Yêu cầu chỉnh sửa" });

        if (_nguoiDungDAL.LayTheoId(MaNguoiDungHienTai)?.MaBoMon != deThi.MaBoMon ||
            _monHocDAL.LayTheoId(deThi.MaMonHoc) is not { DangHoatDong: true } mon || mon.MaBoMon != deThi.MaBoMon ||
            deThi.MaDotThi == null || _dotThiDAL.LayTheoId(deThi.MaDotThi.Value)?.DaDong != false)
            return KetQua.KhongHopLe(new { message = "Kiểm tra bộ môn, môn học và chọn đợt thi đang mở." });

        if (deThi.BanPdf > 0)
        {
            var ban = _deThiDAL.CacBan(id).FirstOrDefault(b => b.SoBan == deThi.BanPdf);
            if (ban == null || ban.LucGui != null || kho.Doc(ban) == null || (ban.CoDapAn && kho.Doc(ban, true) == null))
                return KetQua.KhongHopLe(new { message = "Hãy tải lên bản PDF mới hợp lệ trước khi gửi." });

        }
        var danhSachLoi = QuyTrinhDeThi.KiemTraNoiDung(deThi);
        if (danhSachLoi.Count > 0)
            return KetQua.KhongHopLe(new { message = "Đề chưa đủ điều kiện gửi duyệt", errors = danhSachLoi });

        var boMon = _boMonDAL.LayTheoId(deThi.MaBoMon);
        if (boMon?.MaTruongBoMon == null)
            return KetQua.KhongHopLe(new { message = "Bộ môn chưa có Trưởng bộ môn, hãy liên hệ Admin" });

        bool thanhCong = _deThiDAL.DoiTrangThai(id, deThi.PhienBan, deThi.TrangThai, TrangThaiDeThi.ChoDuyet, HanhDongDeThi.GuiDuyet, MaNguoiDungHienTai, deThi.BanPdf > 0 ? $"PDF V{deThi.BanPdf}" : null);
        if (!thanhCong)
            return KetQua.XungDot(new { message = "Trạng thái đề vừa bị thay đổi, hãy tải lại rồi thử lại" });

        return KetQua.ThanhCong(new { message = "Đã gửi đề cho Trưởng bộ môn duyệt", status = TrangThaiDeThi.ChoDuyet });
    }

    // ===== HÀM PHỤ =====

    // Lấy đề và bảo đảm đề này do chính người đăng nhập soạn
    private (DeThiDTO? deThi, KetQua? loi) TaiDeThiCuaMinh(int id, bool kemCauHoi = false)
    {
        var deThi = _deThiDAL.LayTheoId(id, kemCauHoi);
        if (deThi == null)
            return (null, KetQua.KhongTimThay(new { message = "Không tìm thấy đề thi" }));
        if (deThi.NguoiTao != MaNguoiDungHienTai)
            return (null, KetQua.TuChoi(new { message = "Bạn chỉ được thao tác trên đề do mình soạn" }));
        return (deThi, null);
    }
}
