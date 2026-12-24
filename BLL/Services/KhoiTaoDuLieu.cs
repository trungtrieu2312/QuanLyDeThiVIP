namespace QuanLyDeThiVIP.BLL;

public sealed class KhoiTaoDuLieu(NguoiDungRepository danhSachNguoiDung, BoMonRepository danhSachBoMon)
{
    public void KhoiTao(string? matKhauMau)
    {
        // Kiểm tra kết nối lúc khởi động. Chỉ tạo dữ liệu mẫu khi được cấu hình rõ ràng.
        if (danhSachNguoiDung.Dem() > 0 || string.IsNullOrWhiteSpace(matKhauMau)) return;

        var httt = danhSachBoMon.LayTatCa().First(d => d.Ma == "HTTT");
        var maBam = BCrypt.Net.BCrypt.HashPassword(matKhauMau);

        danhSachNguoiDung.Them("Quản trị viên", "admin@dethi.local", maBam, "Admin", null);
        danhSachNguoiDung.Them("Giáo viên mẫu", "giaovien@dethi.local", maBam, "GiaoVien", httt.Id);
        int tbmId = danhSachNguoiDung.Them("Trưởng bộ môn HTTT", "truongbomon@dethi.local", maBam, "TruongBoMon", httt.Id);
        danhSachNguoiDung.Them("Cán bộ khảo thí", "khaothi@dethi.local", maBam, "KhaoThi", null);

        danhSachBoMon.DatTruongBoMon(httt.Id, tbmId);   // gán Trưởng bộ môn cho bộ môn HTTT
    }
}
