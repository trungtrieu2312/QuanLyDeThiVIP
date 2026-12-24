namespace QuanLyDeThiVIP.BLL;

public sealed class NguoiDungBLL(
    NguoiDungDAL _nguoiDungDAL,
    BoMonDAL _boMonDAL,
    GhiNhatKy _ghiNhatKy,
    IPhienLamViec phienWeb)
{
    private int MaNguoiDungHienTai => int.Parse(phienWeb.User.FindFirst("sub")!.Value);

    public KetQua LayTatCa(string? tuKhoa, string? vaiTro, int? maBoMon)
    {
        var danhSach = _nguoiDungDAL.TimKiem(tuKhoa, vaiTro, maBoMon).Select(ChuyenSangDTO);
        return KetQua.ThanhCong(danhSach);
    }

    public KetQua LayVaiTro()
    {
        return KetQua.ThanhCong(_nguoiDungDAL.LayDanhSachVaiTro());
    }

    public KetQua LayTheoId(int id)
    {
        var nguoiDung = _nguoiDungDAL.LayTheoId(id);
        if (nguoiDung == null) return KetQua.KhongTimThay(new { message = "Không tìm thấy người dùng" });
        return KetQua.ThanhCong(ChuyenSangDTO(nguoiDung));
    }

    public KetQua Tao(YeuCauTaoNguoiDungDTO yeuCau)
    {
        var email = yeuCau.Email.Trim().ToLowerInvariant();
        if (_nguoiDungDAL.EmailDaTonTai(email))
            return KetQua.KhongHopLe(new { message = "Email đã được sử dụng" });

        var loi = KiemTraVaiTroVaBoMon(yeuCau.VaiTro, yeuCau.MaBoMon, out var maBoMon);
        if (loi != null) return KetQua.KhongHopLe(new { message = loi });

        var maBam = BCrypt.Net.BCrypt.HashPassword(yeuCau.MatKhau);
        int id = _nguoiDungDAL.Them(yeuCau.HoTen.Trim(), email, maBam, yeuCau.VaiTro, maBoMon);

        _ghiNhatKy.Ghi("CreateUser", "User", id, $"Tạo tài khoản {email} (vai trò {yeuCau.VaiTro})", ketQua: 201);

        return KetQua.DaTao(id, ChuyenSangDTO(_nguoiDungDAL.LayTheoId(id)!));
    }

    public KetQua CapNhat(int id, YeuCauSuaNguoiDungDTO yeuCau)
    {
        var nguoiDung = _nguoiDungDAL.LayTheoId(id);
        if (nguoiDung == null) return KetQua.KhongTimThay(new { message = "Không tìm thấy người dùng" });

        if (id == MaNguoiDungHienTai && yeuCau.VaiTro != VaiTroHeThong.QuanTriVien)
            return KetQua.KhongHopLe(new { message = "Không thể tự bỏ quyền Admin của chính mình" });

        var loi = KiemTraVaiTroVaBoMon(yeuCau.VaiTro, yeuCau.MaBoMon, out var maBoMon);
        if (loi != null) return KetQua.KhongHopLe(new { message = loi });

        if (_boMonDAL.LayTatCa().Any(b => b.MaTruongBoMon == id &&
            (b.Id != maBoMon || yeuCau.VaiTro != VaiTroHeThong.TruongBoMon)))
            return KetQua.KhongHopLe(new { message = "Hãy bỏ gán trưởng bộ môn trước khi chuyển tài khoản." });

        _nguoiDungDAL.Sua(id, yeuCau.HoTen.Trim(), yeuCau.VaiTro, maBoMon);

        _ghiNhatKy.Ghi("UpdateUser", "User", id, $"Sửa tài khoản {nguoiDung.Email}, vai trò mới {yeuCau.VaiTro}");

        return KetQua.ThanhCong(ChuyenSangDTO(_nguoiDungDAL.LayTheoId(id)!));
    }

    public KetQua Khoa(int id, YeuCauKhoaNguoiDungDTO yeuCau)
    {
        if (_nguoiDungDAL.LayTheoId(id) == null) return KetQua.KhongTimThay(new { message = "Không tìm thấy người dùng" });

        if (id == MaNguoiDungHienTai)
            return KetQua.KhongHopLe(new { message = "Không thể tự khóa tài khoản của chính mình" });

        if (yeuCau.DaKhoa && _boMonDAL.LayTatCa().Any(b => b.MaTruongBoMon == id))
            return KetQua.KhongHopLe(new { message = "Hãy bỏ gán trưởng bộ môn trước khi khóa tài khoản." });
        _nguoiDungDAL.DatTrangThaiKhoa(id, yeuCau.DaKhoa);

        _ghiNhatKy.Ghi(yeuCau.DaKhoa ? "LockUser" : "UnlockUser", "User", id, $"{(yeuCau.DaKhoa ? "Khóa" : "Mở khóa")} tài khoản");

        return KetQua.ThanhCong(new { message = yeuCau.DaKhoa ? "Đã khóa tài khoản" : "Đã mở khóa tài khoản" });
    }

    public KetQua DatLaiMatKhau(int id, YeuCauDatLaiMatKhauDTO yeuCau)
    {
        if (_nguoiDungDAL.LayTheoId(id) == null) return KetQua.KhongTimThay(new { message = "Không tìm thấy người dùng" });

        // must_change_password = true: người dùng phải đổi mật khẩu ở lần đăng nhập sau
        _nguoiDungDAL.DatMatKhau(id, BCrypt.Net.BCrypt.HashPassword(yeuCau.MatKhauMoi), true);

        _ghiNhatKy.Ghi("ResetPassword", "User", id, "Đặt lại mật khẩu");

        return KetQua.ThanhCong(new { message = "Đã đặt lại mật khẩu" });
    }

    // Kiểm tra vai trò hợp lệ và bộ môn phù hợp với vai trò
    private string? KiemTraVaiTroVaBoMon(string vaiTro, int? maBoMon, out int? maBoMonSauCung)
    {
        maBoMonSauCung = null;

        if (!_nguoiDungDAL.LayDanhSachVaiTro().Any(mucVaiTro => mucVaiTro.Ten == vaiTro))
            return "Vai trò không hợp lệ";

        // Chỉ Giáo viên và Trưởng bộ môn thuộc một bộ môn
        if (vaiTro != VaiTroHeThong.GiaoVien && vaiTro != VaiTroHeThong.TruongBoMon)
            return null;

        if (maBoMon == null)
            return "Giáo viên và Trưởng bộ môn phải thuộc một bộ môn";
        if (_boMonDAL.LayTheoId(maBoMon.Value)?.DangHoatDong != true)
            return "Bộ môn không tồn tại hoặc đã ngừng hoạt động";

        maBoMonSauCung = maBoMon;
        return null;
    }

    private static DanhSachNguoiDungDTO ChuyenSangDTO(NguoiDungDTO nguoiDung) => new()
    {
        Id = nguoiDung.Id,
        HoTen = nguoiDung.HoTen,
        Email = nguoiDung.Email,
        VaiTro = nguoiDung.TenVaiTro!,
        MaBoMon = nguoiDung.MaBoMon,
        DaKhoa = nguoiDung.DaKhoa,
        PhaiDoiMatKhau = nguoiDung.PhaiDoiMatKhau,
        LanDangNhapCuoi = nguoiDung.LanDangNhapCuoi,
        LucTao = nguoiDung.LucTao
    };
}
