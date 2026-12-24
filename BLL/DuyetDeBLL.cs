namespace QuanLyDeThiVIP.BLL;

public sealed class DuyetDeBLL(
    KhoPdf _kho,
    DeThiDAL _deThiDAL,
    BoMonDAL _boMonDAL,
    NguoiDungDAL _nguoiDungDAL,
    IPhienLamViec phienWeb)
{
    private int MaNguoiDungHienTai => int.Parse(phienWeb.User.FindFirst("sub")!.Value);

    // ===== DANH SÁCH ĐỀ CỦA BỘ MÔN (không gồm đề Nháp) =====
    public KetQua LayTatCa(string? tuKhoa, int? maMonHoc,
        int? maDotThi, string? trangThai)
    {
        var toi = _nguoiDungDAL.LayTheoId(MaNguoiDungHienTai);
        if (toi?.MaBoMon == null || _boMonDAL.LayTheoId(toi.MaBoMon.Value)?.MaTruongBoMon != toi.Id)
            return KetQua.KhongHopLe(new { message = "Tài khoản chưa được phân công phụ trách bộ môn" });

        var danhSach = _deThiDAL.TimKiem(null, tuKhoa, maMonHoc, maDotThi, trangThai,
            maBoMon: toi.MaBoMon, boQuaNhap: true);
        return KetQua.ThanhCong(danhSach);
    }

    // ===== XEM VÀ ĐÁNH GIÁ ĐỀ =====
    // Trả về đề đầy đủ (kèm đáp án đúng) và bảng thống kê để đánh giá cấu trúc, mức độ
    public KetQua LayTheoId(int id)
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

        return KetQua.ThanhCong(new { exam = deThi, summary = tomTat });
    }

    // Lịch sử xử lý của MỘT đề
    public KetQua LayLichSuDeThi(int id)
    {
        var (_, _, loi) = TaiDeThi(id);
        if (loi != null) return loi;
        return KetQua.ThanhCong(_deThiDAL.LayLichSu(id));
    }

    // ===== XEM LỊCH SỬ XỬ LÝ: các đề đã duyệt / trả về của cả bộ môn =====
    public KetQua LayDaXuLy()
    {
        var toi = _nguoiDungDAL.LayTheoId(MaNguoiDungHienTai);
        if (toi?.MaBoMon == null || _boMonDAL.LayTheoId(toi.MaBoMon.Value)?.MaTruongBoMon != toi.Id)
            return KetQua.KhongHopLe(new { message = "Tài khoản chưa được phân công phụ trách bộ môn" });

        return KetQua.ThanhCong(_deThiDAL.LayDaXuLyTheoBoMon(toi.MaBoMon.Value));
    }

    // ===== DUYỆT ĐỀ =====
    public KetQua Duyet(int id, YeuCauDuyetDTO yeuCau)
    {
        return XuLyDuyet(id, yeuCau.PhienBan, TrangThaiDeThi.DaDuyet, HanhDongDeThi.Duyet,
            string.IsNullOrWhiteSpace(yeuCau.NhanXet) ? null : yeuCau.NhanXet.Trim(),
            "Đã duyệt đề thi");
    }

    // ===== YÊU CẦU CHỈNH SỬA (bắt buộc có nhận xét) =====
    public KetQua TuChoi(int id, YeuCauTuChoiDTO yeuCau)
    {
        return XuLyDuyet(id, yeuCau.PhienBan, TrangThaiDeThi.CanSua, HanhDongDeThi.TuChoi,
            yeuCau.NhanXet.Trim(), "Đã yêu cầu giáo viên chỉnh sửa");
    }

    // ===== HÀM PHỤ =====

    // Duyệt và trả về dùng chung một luồng, chỉ khác trạng thái đích
    private KetQua XuLyDuyet(int id, int? phienBan, string trangThaiMoi, string hanhDong, string? nhanXet, string thongBaoThanhCong)
    {
        var (deThi, toi, loi) = TaiDeThi(id);
        if (loi != null) return loi;

        var boMon = _boMonDAL.LayTheoId(toi!.MaBoMon!.Value);
        if (boMon?.MaTruongBoMon != toi.Id)
            return KetQua.TuChoi(new { message = "Chỉ Trưởng bộ môn được gán cho bộ môn này mới được duyệt đề, hãy liên hệ Admin" });

        if (deThi!.TrangThai != TrangThaiDeThi.ChoDuyet)
            return KetQua.KhongHopLe(new { message = "Chỉ xử lý được đề đang ở trạng thái Chờ duyệt" });

        if (deThi.NguoiTao == toi.Id) return KetQua.TuChoi();
        if (phienBan != deThi.PhienBan)
            return KetQua.XungDot(new { message = "Phiên bản đã thay đổi. Hãy mở lại đề trước khi duyệt." });
        if (deThi.BanPdf > 0)
        {
            var ban = _deThiDAL.CacBan(id).FirstOrDefault(b => b.SoBan == deThi.BanPdf && b.LucGui != null);
            if (trangThaiMoi == TrangThaiDeThi.DaDuyet &&
                (ban == null || _kho.Doc(ban) == null || (ban.CoDapAn && _kho.Doc(ban, true) == null)))
                return KetQua.XungDot(new { message = "Tệp bị thiếu hoặc không khớp với bản gửi duyệt." });
        }

        bool thanhCong = _deThiDAL.DoiTrangThai(id, deThi.PhienBan, TrangThaiDeThi.ChoDuyet, trangThaiMoi, hanhDong, toi.Id, nhanXet);
        if (!thanhCong)
            return KetQua.XungDot(new { message = "Trạng thái đề vừa bị thay đổi, hãy tải lại rồi thử lại" });

        return KetQua.ThanhCong(new { message = thongBaoThanhCong, status = trangThaiMoi });
    }

    // Lấy đề và bảo đảm đề thuộc bộ môn của người đang đăng nhập
    private (DeThiDTO? deThi, NguoiDungDTO? toi, KetQua? loi) TaiDeThi(int id, bool kemCauHoi = false)
    {
        var toi = _nguoiDungDAL.LayTheoId(MaNguoiDungHienTai);
        if (toi?.MaBoMon == null || _boMonDAL.LayTheoId(toi.MaBoMon.Value)?.MaTruongBoMon != toi.Id)
            return (null, null, KetQua.KhongHopLe(new { message = "Tài khoản chưa được phân công phụ trách bộ môn" }));

        var deThi = _deThiDAL.LayTheoId(id, kemCauHoi);

        // Đề không tồn tại, đề Nháp, hoặc đề của bộ môn khác: đều trả "không tìm thấy"
        // để người dùng không dò ra được đề của bộ môn khác có tồn tại hay không
        if (deThi == null || deThi.TrangThai == TrangThaiDeThi.Nhap || deThi.MaBoMon != toi.MaBoMon)
            return (null, null, KetQua.KhongTimThay(new { message = "Không tìm thấy đề thi" }));

        return (deThi, toi, null);
    }
}
