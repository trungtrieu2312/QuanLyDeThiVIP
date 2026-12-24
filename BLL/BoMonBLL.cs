namespace QuanLyDeThiVIP.BLL;

public sealed class BoMonBLL(
    KhoaDAL _khoaDAL,
    BoMonDAL _boMonDAL,
    NguoiDungDAL _nguoiDungDAL)
{
    public KetQua LayTatCa(bool chiHoatDong = false)
    {
        return KetQua.ThanhCong(_boMonDAL.LayTatCa(chiHoatDong));
    }

    public KetQua LayTheoId(int id)
    {
        var d = _boMonDAL.LayTheoId(id);
        return d == null ? KetQua.KhongTimThay(new { message = "Không tìm thấy bộ môn" }) : KetQua.ThanhCong(d);
    }

    public KetQua Tao(YeuCauBoMonDTO yeuCau)
    {
        if (!_khoaDAL.LayTatCa().Any(k => k.Id == yeuCau.MaKhoa && k.HoatDong))
            return KetQua.KhongHopLe(new { message = "Hãy chọn khoa đang hoạt động" });
        var ma = yeuCau.Ma.Trim().ToUpperInvariant();
        if (_boMonDAL.MaDaTonTai(ma))
            return KetQua.KhongHopLe(new { message = "Mã bộ môn đã tồn tại" });

        int id = _boMonDAL.Them(ma, yeuCau.Ten.Trim(), yeuCau.MaKhoa);
        return KetQua.DaTao(id, _boMonDAL.LayTheoId(id));
    }

    public KetQua CapNhat(int id, YeuCauBoMonDTO yeuCau)
    {
        if (!_boMonDAL.TonTai(id)) return KetQua.KhongTimThay(new { message = "Không tìm thấy bộ môn" });

        if (!_khoaDAL.LayTatCa().Any(k => k.Id == yeuCau.MaKhoa && k.HoatDong))
            return KetQua.KhongHopLe(new { message = "Hãy chọn khoa đang hoạt động" });
        var ma = yeuCau.Ma.Trim().ToUpperInvariant();
        if (_boMonDAL.MaDaTonTai(ma, id))
            return KetQua.KhongHopLe(new { message = "Mã bộ môn đã tồn tại" });

        _boMonDAL.Sua(id, ma, yeuCau.Ten.Trim(), yeuCau.MaKhoa);
        return KetQua.ThanhCong(_boMonDAL.LayTheoId(id));
    }

    public KetQua DatHoatDong(int id, YeuCauKichHoatDTO yeuCau)
    {
        if (!_boMonDAL.TonTai(id)) return KetQua.KhongTimThay(new { message = "Không tìm thấy bộ môn" });

        if (!yeuCau.DangHoatDong && _boMonDAL.CoMonDangHoatDong(id))
            return KetQua.KhongHopLe(new { message = "Bộ môn còn môn học đang hoạt động, hãy ẩn các môn học trước" });

        if (yeuCau.DangHoatDong && !_khoaDAL.LayTatCa().Any(k => k.Id == _boMonDAL.LayTheoId(id)?.MaKhoa && k.HoatDong))
            return KetQua.KhongHopLe(new { message = "Khoa đã ngừng hoạt động" });
        _boMonDAL.DatHoatDong(id, yeuCau.DangHoatDong);
        return KetQua.ThanhCong(new { message = yeuCau.DangHoatDong ? "Đã kích hoạt bộ môn" : "Đã ẩn bộ môn" });
    }

    public KetQua DatTruongBoMon(int id, YeuCauDatTruongBoMonDTO yeuCau)
    {
        if (!_boMonDAL.TonTai(id)) return KetQua.KhongTimThay(new { message = "Không tìm thấy bộ môn" });

        if (yeuCau.MaNguoiDung.HasValue)
        {
            var nguoiDung = _nguoiDungDAL.LayTheoId(yeuCau.MaNguoiDung.Value);
            if (nguoiDung == null)
                return KetQua.KhongHopLe(new { message = "Người dùng không tồn tại" });
            if (nguoiDung.TenVaiTro != VaiTroHeThong.TruongBoMon)
                return KetQua.KhongHopLe(new { message = "Người được gán phải có vai trò Trưởng bộ môn" });
            if (nguoiDung.MaBoMon != id)
                return KetQua.KhongHopLe(new { message = "Người này không thuộc bộ môn đang chọn" });
            if (nguoiDung.DaKhoa)
                return KetQua.KhongHopLe(new { message = "Tài khoản này đang bị khóa" });
        }

        _boMonDAL.DatTruongBoMon(id, yeuCau.MaNguoiDung);
        return KetQua.ThanhCong(_boMonDAL.LayTheoId(id));
    }
}
