using QuanLyDeThiAPI.Repositories;

namespace QuanLyDeThiAPI.Services;

public static class KhoiTaoDuLieu
{
    private const string DefaultPassword = "Dethi@123";   // đổi sau khi đăng nhập

    public static void Seed(IServiceProvider sp)
    {
        var users = sp.GetRequiredService<NguoiDungDAL>();
        var depts = sp.GetRequiredService<BoMonDAL>();

        if (users.Dem() > 0) return;   // đã có user thì không seed lại

        var httt = depts.LayTatCa().First(d => d.Code == "HTTT");
        var hash = BCrypt.Net.BCrypt.HashPassword(DefaultPassword);

        users.Them("Quản trị viên", "admin@dethi.local", hash, "Admin", null);
        users.Them("Giáo viên mẫu", "giaovien@dethi.local", hash, "GiaoVien", httt.Id);
        int tbmId = users.Them("Trưởng bộ môn HTTT", "truongbomon@dethi.local", hash, "TruongBoMon", httt.Id);
        users.Them("Cán bộ khảo thí", "khaothi@dethi.local", hash, "KhaoThi", null);

        depts.SetHead(httt.Id, tbmId);   // gán Trưởng bộ môn cho bộ môn HTTT
    }
}