using QuanLyDeThiAPI.Repositories;

namespace QuanLyDeThiAPI.Services;

public static class KhoiTaoDuLieu
{
    private const string MatKhauMacDinh = "Dethi@123";   // đổi sau khi đăng nhập

    public static void KhoiTao(IServiceProvider nhaCungCap)
    {
        var danhSachNguoiDung = nhaCungCap.GetRequiredService<NguoiDungRepository>();
        var danhSachBoMon = nhaCungCap.GetRequiredService<BoMonRepository>();

        if (danhSachNguoiDung.Dem() > 0) return;   // Không tạo lại dữ liệu mẫu khi đã có người dùng.

        var httt = danhSachBoMon.LayTatCa().First(d => d.Ma == "HTTT");
        var maBam = BCrypt.Net.BCrypt.HashPassword(MatKhauMacDinh);

        danhSachNguoiDung.Them("Quản trị viên", "admin@dethi.local", maBam, "Admin", null);
        danhSachNguoiDung.Them("Giáo viên mẫu", "giaovien@dethi.local", maBam, "GiaoVien", httt.Id);
        int tbmId = danhSachNguoiDung.Them("Trưởng bộ môn HTTT", "truongbomon@dethi.local", maBam, "TruongBoMon", httt.Id);
        danhSachNguoiDung.Them("Cán bộ khảo thí", "khaothi@dethi.local", maBam, "KhaoThi", null);

        danhSachBoMon.DatTruongBoMon(httt.Id, tbmId);   // gán Trưởng bộ môn cho bộ môn HTTT
    }
}