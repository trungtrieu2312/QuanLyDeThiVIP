namespace QuanLyDeThiVIP.BLL;

public sealed class MonHocBLL(
    MonHocDAL _monHocDAL,
    BoMonDAL _boMonDAL)
{
    public KetQua LayTatCa(int? maBoMon, bool chiHoatDong = false, string? tuKhoa = null)
    {
        return KetQua.ThanhCong(_monHocDAL.LayTatCa(maBoMon, chiHoatDong, tuKhoa));
    }

    public KetQua LayTheoId(int id)
    {
        var s = _monHocDAL.LayTheoId(id);
        return s == null ? KetQua.KhongTimThay(new { message = "Không tìm thấy môn học" }) : KetQua.ThanhCong(s);
    }

    public KetQua Tao(YeuCauMonHocDTO yeuCau)
    {
        var ma = yeuCau.Ma.Trim().ToUpperInvariant();
        if (_monHocDAL.MaDaTonTai(ma))
            return KetQua.KhongHopLe(new { message = "Mã môn học đã tồn tại" });
        if (!_boMonDAL.TonTai(yeuCau.MaBoMon!.Value))
            return KetQua.KhongHopLe(new { message = "Bộ môn không tồn tại" });

        int id = _monHocDAL.Them(ma, yeuCau.Ten.Trim(), yeuCau.MaBoMon.Value);
        return KetQua.DaTao(id, _monHocDAL.LayTheoId(id));
    }

    public KetQua CapNhat(int id, YeuCauMonHocDTO yeuCau)
    {
        if (_monHocDAL.LayTheoId(id) == null)
            return KetQua.KhongTimThay(new { message = "Không tìm thấy môn học" });

        var ma = yeuCau.Ma.Trim().ToUpperInvariant();
        if (_monHocDAL.MaDaTonTai(ma, id))
            return KetQua.KhongHopLe(new { message = "Mã môn học đã tồn tại" });
        if (!_boMonDAL.TonTai(yeuCau.MaBoMon!.Value))
            return KetQua.KhongHopLe(new { message = "Bộ môn không tồn tại" });

        _monHocDAL.CapNhat(id, ma, yeuCau.Ten.Trim(), yeuCau.MaBoMon.Value);
        return KetQua.ThanhCong(_monHocDAL.LayTheoId(id));
    }

    public KetQua DatHoatDong(int id, YeuCauKichHoatDTO yeuCau)
    {
        if (_monHocDAL.LayTheoId(id) == null)
            return KetQua.KhongTimThay(new { message = "Không tìm thấy môn học" });

        _monHocDAL.DatHoatDong(id, yeuCau.DangHoatDong);
        return KetQua.ThanhCong(new { message = yeuCau.DangHoatDong ? "Đã kích hoạt môn học" : "Đã ẩn môn học" });
    }
}
