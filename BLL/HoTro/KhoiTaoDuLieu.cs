namespace QuanLyDeThiVIP.BLL;

public sealed class KhoiTaoDuLieu(NguoiDungDAL nguoiDungDAL, BoMonDAL boMonDAL)
{
    public void KhoiTao(string? matKhauMau)
    {
        // Kiểm tra kết nối lúc khởi động. Chỉ tạo dữ liệu mẫu khi được cấu hình rõ ràng.
        if (nguoiDungDAL.Dem() > 0 || string.IsNullOrWhiteSpace(matKhauMau)) return;

        var httt = boMonDAL.LayTatCa().First(d => d.Ma == "HTTT");
        var maBam = BCrypt.Net.BCrypt.HashPassword(matKhauMau);

        nguoiDungDAL.Them("Quản trị viên", "admin@dethi.local", maBam, "Admin", null);
        nguoiDungDAL.Them("Giáo viên mẫu", "giaovien@dethi.local", maBam, "GiaoVien", httt.Id);
        int tbmId = nguoiDungDAL.Them("Trưởng bộ môn HTTT", "truongbomon@dethi.local", maBam, "TruongBoMon", httt.Id);
        nguoiDungDAL.Them("Cán bộ khảo thí", "khaothi@dethi.local", maBam, "KhaoThi", null);

        boMonDAL.DatTruongBoMon(httt.Id, tbmId);   // gán Trưởng bộ môn cho bộ môn HTTT
    }
}
