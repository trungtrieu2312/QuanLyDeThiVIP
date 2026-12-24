namespace QuanLyDeThiVIP.BLL;

public sealed class MonHocService(
    MonHocRepository _monHoc,
    BoMonRepository _boMon)
{
    public KetQua LayTatCa(int? maBoMon, bool chiHoatDong = false, string? tuKhoa = null)
    {
        return KetQua.ThanhCong(_monHoc.LayTatCa(maBoMon, chiHoatDong, tuKhoa));
    }

    public KetQua LayTheoId(int id)
    {
        var s = _monHoc.LayTheoId(id);
        return s == null ? KetQua.KhongTimThay(new { message = "Không tìm thấy môn học" }) : KetQua.ThanhCong(s);
    }

    public KetQua Tao(YeuCauMonHoc yeuCau)
    {
        var ma = yeuCau.Ma.Trim().ToUpperInvariant();
        if (_monHoc.MaDaTonTai(ma))
            return KetQua.KhongHopLe(new { message = "Mã môn học đã tồn tại" });
        if (!_boMon.TonTai(yeuCau.MaBoMon!.Value))
            return KetQua.KhongHopLe(new { message = "Bộ môn không tồn tại" });

        int id = _monHoc.Them(ma, yeuCau.Ten.Trim(), yeuCau.MaBoMon.Value);
        return KetQua.DaTao(id, _monHoc.LayTheoId(id));
    }

    public KetQua CapNhat(int id, YeuCauMonHoc yeuCau)
    {
        if (_monHoc.LayTheoId(id) == null)
            return KetQua.KhongTimThay(new { message = "Không tìm thấy môn học" });

        var ma = yeuCau.Ma.Trim().ToUpperInvariant();
        if (_monHoc.MaDaTonTai(ma, id))
            return KetQua.KhongHopLe(new { message = "Mã môn học đã tồn tại" });
        if (!_boMon.TonTai(yeuCau.MaBoMon!.Value))
            return KetQua.KhongHopLe(new { message = "Bộ môn không tồn tại" });

        _monHoc.CapNhat(id, ma, yeuCau.Ten.Trim(), yeuCau.MaBoMon.Value);
        return KetQua.ThanhCong(_monHoc.LayTheoId(id));
    }

    public KetQua DatHoatDong(int id, YeuCauKichHoat yeuCau)
    {
        if (_monHoc.LayTheoId(id) == null)
            return KetQua.KhongTimThay(new { message = "Không tìm thấy môn học" });

        _monHoc.DatHoatDong(id, yeuCau.DangHoatDong);
        return KetQua.ThanhCong(new { message = yeuCau.DangHoatDong ? "Đã kích hoạt môn học" : "Đã ẩn môn học" });
    }
}
