namespace QuanLyDeThiVIP.BLL;

public sealed class XacThucBLL(
    NguoiDungDAL _nguoiDungDAL,
    DichVuToken _dichVuToken,
    GhiNhatKy _ghiNhatKy,
    IPhienLamViec phienWeb)
{
    private int MaNguoiDungHienTai => int.Parse(phienWeb.User.FindFirst("sub")!.Value);

    public KetQua DangNhap(YeuCauDangNhapDTO yeuCau)
    {
        var nguoiDung = _nguoiDungDAL.LayTheoEmail(yeuCau.Email.Trim());

        // Sai email hoặc sai mật khẩu đều trả cùng một thông báo, để không lộ email nào tồn tại
        if (nguoiDung == null || !BCrypt.Net.BCrypt.Verify(yeuCau.MatKhau, nguoiDung.MaBamMatKhau))
        {
            _ghiNhatKy.Ghi("LoginFailed", "User", nguoiDung?.Id, $"Đăng nhập thất bại: {yeuCau.Email}", nguoiDung?.Id, 401);
            return KetQua.ChuaDangNhap(new { message = "Email hoặc mật khẩu không đúng" });
        }

        if (nguoiDung.DaKhoa)
        {
            _ghiNhatKy.Ghi("LoginBlocked", "User", nguoiDung.Id, "Tài khoản bị khóa", nguoiDung.Id, 403);
            return KetQua.TuChoi(new { message = "Tài khoản đã bị khóa, vui lòng liên hệ quản trị viên" });
        }

        _nguoiDungDAL.CapNhatLanDangNhapCuoi(nguoiDung.Id);
        var phien = Guid.NewGuid().ToString("N");
        var (token, thoiDiemHetHan) = _dichVuToken.TaoToken(nguoiDung, phien);
        _ghiNhatKy.Ghi("Login", "User", nguoiDung.Id, "Đăng nhập thành công", nguoiDung.Id, phien: phien);

        return KetQua.ThanhCong(new PhanHoiDangNhapDTO
        {
            Token = token,
            LucHetHan = thoiDiemHetHan,
            NguoiDung = ChuyenSangDTO(nguoiDung)
        });
    }

    public KetQua DangXuat()
    {
        _ghiNhatKy.Ghi("Logout", "User", MaNguoiDungHienTai, "Đăng xuất");
        return KetQua.ThanhCong();
    }

    // Trả về thông tin người đang đăng nhập.
    public KetQua ThongTinCuaToi()
    {
        var nguoiDung = _nguoiDungDAL.LayTheoId(MaNguoiDungHienTai);
        if (nguoiDung == null || nguoiDung.DaKhoa) return KetQua.ChuaDangNhap();
        return KetQua.ThanhCong(ChuyenSangDTO(nguoiDung));
    }

    // Đổi mật khẩu (mọi vai trò). Sau khi đổi, cờ "phải đổi mật khẩu" được tắt.
    public KetQua DoiMatKhau(YeuCauDoiMatKhauDTO yeuCau)
    {
        var nguoiDung = _nguoiDungDAL.LayTheoId(MaNguoiDungHienTai);
        if (nguoiDung == null || nguoiDung.DaKhoa) return KetQua.ChuaDangNhap();

        if (!BCrypt.Net.BCrypt.Verify(yeuCau.MatKhauHienTai, nguoiDung.MaBamMatKhau))
            return KetQua.KhongHopLe(new { message = "Mật khẩu hiện tại không đúng" });

        if (yeuCau.MatKhauHienTai == yeuCau.MatKhauMoi)
            return KetQua.KhongHopLe(new { message = "Mật khẩu mới phải khác mật khẩu hiện tại" });

        _nguoiDungDAL.DatMatKhau(nguoiDung.Id, BCrypt.Net.BCrypt.HashPassword(yeuCau.MatKhauMoi), false);
        _ghiNhatKy.Ghi("ChangePassword", "User", nguoiDung.Id, "Đổi mật khẩu");

        return KetQua.ThanhCong(new { message = "Đổi mật khẩu thành công" });
    }

    private static ThongTinNguoiDungDTO ChuyenSangDTO(NguoiDungDTO nguoiDung) => new()
    {
        Id = nguoiDung.Id,
        HoTen = nguoiDung.HoTen,
        Email = nguoiDung.Email,
        VaiTro = nguoiDung.TenVaiTro!,
        MaBoMon = nguoiDung.MaBoMon,
        PhaiDoiMatKhau = nguoiDung.PhaiDoiMatKhau
    };
}
