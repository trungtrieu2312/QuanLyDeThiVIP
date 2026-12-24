namespace QuanLyDeThiVIP.BLL;

public sealed class BoMonService(
    KhoaRepository _khoa,
    BoMonRepository _boMon,
    NguoiDungRepository _nguoiDung)
{
    public KetQua LayTatCa(bool chiHoatDong = false)
    {
        return KetQua.ThanhCong(_boMon.LayTatCa(chiHoatDong));
    }

    public KetQua LayTheoId(int id)
    {
        var d = _boMon.LayTheoId(id);
        return d == null ? KetQua.KhongTimThay(new { message = "Không tìm thấy bộ môn" }) : KetQua.ThanhCong(d);
    }

    public KetQua Tao(YeuCauBoMon yeuCau)
    {
        if (!_khoa.LayTatCa().Any(k => k.Id == yeuCau.MaKhoa && k.HoatDong))
            return KetQua.KhongHopLe(new { message = "Hãy chọn khoa đang hoạt động" });
        var ma = yeuCau.Ma.Trim().ToUpperInvariant();
        if (_boMon.MaDaTonTai(ma))
            return KetQua.KhongHopLe(new { message = "Mã bộ môn đã tồn tại" });

        int id = _boMon.Them(ma, yeuCau.Ten.Trim(), yeuCau.MaKhoa);
        return KetQua.DaTao(id, _boMon.LayTheoId(id));
    }

    public KetQua CapNhat(int id, YeuCauBoMon yeuCau)
    {
        if (!_boMon.TonTai(id)) return KetQua.KhongTimThay(new { message = "Không tìm thấy bộ môn" });

        if (!_khoa.LayTatCa().Any(k => k.Id == yeuCau.MaKhoa && k.HoatDong))
            return KetQua.KhongHopLe(new { message = "Hãy chọn khoa đang hoạt động" });
        var ma = yeuCau.Ma.Trim().ToUpperInvariant();
        if (_boMon.MaDaTonTai(ma, id))
            return KetQua.KhongHopLe(new { message = "Mã bộ môn đã tồn tại" });

        _boMon.Sua(id, ma, yeuCau.Ten.Trim(), yeuCau.MaKhoa);
        return KetQua.ThanhCong(_boMon.LayTheoId(id));
    }

    public KetQua DatHoatDong(int id, YeuCauKichHoat yeuCau)
    {
        if (!_boMon.TonTai(id)) return KetQua.KhongTimThay(new { message = "Không tìm thấy bộ môn" });

        if (!yeuCau.DangHoatDong && _boMon.CoMonDangHoatDong(id))
            return KetQua.KhongHopLe(new { message = "Bộ môn còn môn học đang hoạt động, hãy ẩn các môn học trước" });

        if (yeuCau.DangHoatDong && !_khoa.LayTatCa().Any(k => k.Id == _boMon.LayTheoId(id)?.MaKhoa && k.HoatDong))
            return KetQua.KhongHopLe(new { message = "Khoa đã ngừng hoạt động" });
        _boMon.DatHoatDong(id, yeuCau.DangHoatDong);
        return KetQua.ThanhCong(new { message = yeuCau.DangHoatDong ? "Đã kích hoạt bộ môn" : "Đã ẩn bộ môn" });
    }

    public KetQua DatTruongBoMon(int id, YeuCauDatTruongBoMon yeuCau)
    {
        if (!_boMon.TonTai(id)) return KetQua.KhongTimThay(new { message = "Không tìm thấy bộ môn" });

        if (yeuCau.MaNguoiDung.HasValue)
        {
            var nguoiDung = _nguoiDung.LayTheoId(yeuCau.MaNguoiDung.Value);
            if (nguoiDung == null)
                return KetQua.KhongHopLe(new { message = "Người dùng không tồn tại" });
            if (nguoiDung.TenVaiTro != VaiTroHeThong.TruongBoMon)
                return KetQua.KhongHopLe(new { message = "Người được gán phải có vai trò Trưởng bộ môn" });
            if (nguoiDung.MaBoMon != id)
                return KetQua.KhongHopLe(new { message = "Người này không thuộc bộ môn đang chọn" });
            if (nguoiDung.DaKhoa)
                return KetQua.KhongHopLe(new { message = "Tài khoản này đang bị khóa" });
        }

        _boMon.DatTruongBoMon(id, yeuCau.MaNguoiDung);
        return KetQua.ThanhCong(_boMon.LayTheoId(id));
    }
}
