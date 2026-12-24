namespace QuanLyDeThiVIP.BLL;

public class GhiNhatKy
{
    private readonly NhatKyHoatDongDAL _khoDuLieu;
    private readonly IPhienLamViec _phienWeb;
    private readonly ILogger<GhiNhatKy> _boGhiLog;

    public GhiNhatKy(NhatKyHoatDongDAL nhatKyHoatDongDAL, IPhienLamViec phienWeb, ILogger<GhiNhatKy> boGhiLog)
    {
        _khoDuLieu = nhatKyHoatDongDAL;
        _phienWeb = phienWeb;
        _boGhiLog = boGhiLog;
    }

    // userId: truyền vào khi người dùng chưa đăng nhập (ví dụ lúc đăng nhập). Bỏ trống thì lấy từ token.
    public void Ghi(string hanhDong, string? loaiDoiTuong = null, int? maDoiTuong = null,
        string? chiTiet = null, int? maNguoiDung = null, int ketQua = 200, string? phien = null)
    {
        try
        {
            var nguCanh = _phienWeb;

            int? maTaiKhoan = maNguoiDung;
            if (maTaiKhoan == null && nguCanh.User.Identity?.IsAuthenticated == true
                && int.TryParse(nguCanh.User.FindFirst("sub")?.Value, out var daPhanTich))
            {
                maTaiKhoan = daPhanTich;
            }

            var ip = nguCanh.DiaChiIP;

            if (hanhDong is not ("Login" or "LoginFailed" or "LoginBlocked"))
                phien ??= nguCanh.User.FindFirst("sid")?.Value;
            var thietBi = nguCanh.ThietBi;
            _khoDuLieu.Them(maTaiKhoan, CatChuoi(hanhDong, 50)!, CatChuoi(loaiDoiTuong, 50), maDoiTuong, CatChuoi(chiTiet, 500), CatChuoi(ip, 45), phien, CatChuoi(thietBi, 250), ketQua);
            nguCanh.DaGhiNhatKy();
        }
        catch (Exception ngoaiLe)
        {
            if (hanhDong == "Logout") throw;
            _boGhiLog.LogError(ngoaiLe, "Không ghi được nhật ký hoạt động");
        }
    }

    // Cột trong CSDL có giới hạn độ dài, cắt bớt để không bị lỗi khi chuỗi quá dài
    private static string? CatChuoi(string? s, int toiDa) =>
        s == null || s.Length <= toiDa ? s : s[..toiDa];
}
