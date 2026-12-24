namespace QuanLyDeThiVIP.BLL;

public sealed class DotThiBLL(
    DotThiDAL _dotThiDAL)
{
    public KetQua LayTatCa(bool chiDangMo = false)
    {
        return KetQua.ThanhCong(_dotThiDAL.LayTatCa(chiDangMo));
    }

    public KetQua LayTheoId(int id)
    {
        var p = _dotThiDAL.LayTheoId(id);
        return p == null ? KetQua.KhongTimThay(new { message = "Không tìm thấy đợt thi" }) : KetQua.ThanhCong(p);
    }

    public KetQua Tao(YeuCauDotThiDTO yeuCau)
    {
        var loi = KiemTra(yeuCau);
        if (loi != null) return KetQua.KhongHopLe(new { message = loi });

        int id = _dotThiDAL.Them(yeuCau.Ten.Trim(), yeuCau.NamHoc.Trim(), yeuCau.HocKy, yeuCau.NgayBatDau, yeuCau.NgayKetThuc);
        return KetQua.DaTao(id, _dotThiDAL.LayTheoId(id));
    }

    public KetQua CapNhat(int id, YeuCauDotThiDTO yeuCau)
    {
        if (_dotThiDAL.LayTheoId(id) == null)
            return KetQua.KhongTimThay(new { message = "Không tìm thấy đợt thi" });

        var loi = KiemTra(yeuCau);
        if (loi != null) return KetQua.KhongHopLe(new { message = loi });

        _dotThiDAL.CapNhat(id, yeuCau.Ten.Trim(), yeuCau.NamHoc.Trim(), yeuCau.HocKy, yeuCau.NgayBatDau, yeuCau.NgayKetThuc);
        return KetQua.ThanhCong(_dotThiDAL.LayTheoId(id));
    }

    public KetQua Dong(int id, YeuCauDongDotThiDTO yeuCau)
    {
        if (_dotThiDAL.LayTheoId(id) == null)
            return KetQua.KhongTimThay(new { message = "Không tìm thấy đợt thi" });

        _dotThiDAL.DatTrangThaiDong(id, yeuCau.DaDong);
        return KetQua.ThanhCong(new { message = yeuCau.DaDong ? "Đã đóng đợt thi" : "Đã mở lại đợt thi" });
    }

    private static string? KiemTra(YeuCauDotThiDTO yeuCau)
    {
        // Năm học dạng 2026-2027: hai năm liên tiếp
        var m = System.Text.RegularExpressions.Regex.Match(yeuCau.NamHoc.Trim(), @"^(\d{4})-(\d{4})$");
        if (!m.Success || int.Parse(m.Groups[2].Value) != int.Parse(m.Groups[1].Value) + 1)
            return "Năm học phải có dạng 2026-2027 (hai năm liên tiếp)";

        if (yeuCau.NgayBatDau.HasValue && yeuCau.NgayKetThuc.HasValue && yeuCau.NgayKetThuc < yeuCau.NgayBatDau)
            return "Ngày kết thúc phải sau hoặc bằng ngày bắt đầu";

        return null;
    }
}
