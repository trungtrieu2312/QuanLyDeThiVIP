namespace QuanLyDeThiVIP.BLL;

public sealed class NguoiDungService(
    NguoiDungRepository _nguoiDung,
    BoMonRepository _boMon,
    GhiNhatKy _ghiNhatKy,
    IPhienLamViec phienWeb)
{
    private int MaNguoiDungHienTai => int.Parse(phienWeb.User.FindFirst("sub")!.Value);

    public KetQua LayTatCa(string? tuKhoa, string? vaiTro, int? maBoMon)
    {
        var danhSach = _nguoiDung.TimKiem(tuKhoa, vaiTro, maBoMon).Select(ChuyenSangDto);
        return KetQua.ThanhCong(danhSach);
    }

    public KetQua LayVaiTro()
    {
        return KetQua.ThanhCong(_nguoiDung.LayDanhSachVaiTro());
    }

    public KetQua LayTheoId(int id)
    {
        var nguoiDung = _nguoiDung.LayTheoId(id);
        if (nguoiDung == null) return KetQua.KhongTimThay(new { message = "Không tìm thấy người dùng" });
        return KetQua.ThanhCong(ChuyenSangDto(nguoiDung));
    }

    public KetQua Tao(YeuCauTaoNguoiDung yeuCau)
    {
        var email = yeuCau.Email.Trim().ToLowerInvariant();
        if (_nguoiDung.EmailDaTonTai(email))
            return KetQua.KhongHopLe(new { message = "Email đã được sử dụng" });

        var loi = KiemTraVaiTroVaBoMon(yeuCau.VaiTro, yeuCau.MaBoMon, out var maBoMon);
        if (loi != null) return KetQua.KhongHopLe(new { message = loi });

        var maBam = BCrypt.Net.BCrypt.HashPassword(yeuCau.MatKhau);
        int id = _nguoiDung.Them(yeuCau.HoTen.Trim(), email, maBam, yeuCau.VaiTro, maBoMon);

        _ghiNhatKy.Ghi("CreateUser", "User", id, $"Tạo tài khoản {email} (vai trò {yeuCau.VaiTro})", ketQua: 201);

        return KetQua.DaTao(id, ChuyenSangDto(_nguoiDung.LayTheoId(id)!));
    }

    public KetQua CapNhat(int id, YeuCauSuaNguoiDung yeuCau)
    {
        var nguoiDung = _nguoiDung.LayTheoId(id);
        if (nguoiDung == null) return KetQua.KhongTimThay(new { message = "Không tìm thấy người dùng" });

        if (id == MaNguoiDungHienTai && yeuCau.VaiTro != VaiTroHeThong.QuanTriVien)
            return KetQua.KhongHopLe(new { message = "Không thể tự bỏ quyền Admin của chính mình" });

        var loi = KiemTraVaiTroVaBoMon(yeuCau.VaiTro, yeuCau.MaBoMon, out var maBoMon);
        if (loi != null) return KetQua.KhongHopLe(new { message = loi });

        if (_boMon.LayTatCa().Any(b => b.MaTruongBoMon == id &&
            (b.Id != maBoMon || yeuCau.VaiTro != VaiTroHeThong.TruongBoMon)))
            return KetQua.KhongHopLe(new { message = "Hãy bỏ gán trưởng bộ môn trước khi chuyển tài khoản." });

        _nguoiDung.Sua(id, yeuCau.HoTen.Trim(), yeuCau.VaiTro, maBoMon);

        _ghiNhatKy.Ghi("UpdateUser", "User", id, $"Sửa tài khoản {nguoiDung.Email}, vai trò mới {yeuCau.VaiTro}");

        return KetQua.ThanhCong(ChuyenSangDto(_nguoiDung.LayTheoId(id)!));
    }

    public KetQua Khoa(int id, YeuCauKhoaNguoiDung yeuCau)
    {
        if (_nguoiDung.LayTheoId(id) == null) return KetQua.KhongTimThay(new { message = "Không tìm thấy người dùng" });

        if (id == MaNguoiDungHienTai)
            return KetQua.KhongHopLe(new { message = "Không thể tự khóa tài khoản của chính mình" });

        if (yeuCau.DaKhoa && _boMon.LayTatCa().Any(b => b.MaTruongBoMon == id))
            return KetQua.KhongHopLe(new { message = "Hãy bỏ gán trưởng bộ môn trước khi khóa tài khoản." });
        _nguoiDung.DatTrangThaiKhoa(id, yeuCau.DaKhoa);

        _ghiNhatKy.Ghi(yeuCau.DaKhoa ? "LockUser" : "UnlockUser", "User", id, $"{(yeuCau.DaKhoa ? "Khóa" : "Mở khóa")} tài khoản");

        return KetQua.ThanhCong(new { message = yeuCau.DaKhoa ? "Đã khóa tài khoản" : "Đã mở khóa tài khoản" });
    }

    public KetQua DatLaiMatKhau(int id, YeuCauDatLaiMatKhau yeuCau)
    {
        if (_nguoiDung.LayTheoId(id) == null) return KetQua.KhongTimThay(new { message = "Không tìm thấy người dùng" });

        // must_change_password = true: người dùng phải đổi mật khẩu ở lần đăng nhập sau
        _nguoiDung.DatMatKhau(id, BCrypt.Net.BCrypt.HashPassword(yeuCau.MatKhauMoi), true);

        _ghiNhatKy.Ghi("ResetPassword", "User", id, "Đặt lại mật khẩu");

        return KetQua.ThanhCong(new { message = "Đã đặt lại mật khẩu" });
    }

    // Kiểm tra vai trò hợp lệ và bộ môn phù hợp với vai trò
    private string? KiemTraVaiTroVaBoMon(string vaiTro, int? maBoMon, out int? maBoMonSauCung)
    {
        maBoMonSauCung = null;

        if (!_nguoiDung.LayDanhSachVaiTro().Any(mucVaiTro => mucVaiTro.Ten == vaiTro))
            return "Vai trò không hợp lệ";

        // Chỉ Giáo viên và Trưởng bộ môn thuộc một bộ môn
        if (vaiTro != VaiTroHeThong.GiaoVien && vaiTro != VaiTroHeThong.TruongBoMon)
            return null;

        if (maBoMon == null)
            return "Giáo viên và Trưởng bộ môn phải thuộc một bộ môn";
        if (_boMon.LayTheoId(maBoMon.Value)?.DangHoatDong != true)
            return "Bộ môn không tồn tại hoặc đã ngừng hoạt động";

        maBoMonSauCung = maBoMon;
        return null;
    }

    private static DanhSachNguoiDungDto ChuyenSangDto(NguoiDung nguoiDung) => new()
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
