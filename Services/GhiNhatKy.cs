using QuanLyDeThiAPI.Repositories;

namespace QuanLyDeThiAPI.Services;

public class GhiNhatKy
{
    private readonly NhatKyHoatDongRepository _khoDuLieu;
    private readonly IHttpContextAccessor _http;
    private readonly ILogger<GhiNhatKy> _boGhiLog;

    public GhiNhatKy(NhatKyHoatDongRepository khoDuLieu, IHttpContextAccessor http, ILogger<GhiNhatKy> boGhiLog)
    {
        _khoDuLieu = khoDuLieu;
        _http = http;
        _boGhiLog = boGhiLog;
    }

    // userId: truyền vào khi người dùng chưa đăng nhập (ví dụ lúc đăng nhập). Bỏ trống thì lấy từ token.
    public void Ghi(string hanhDong, string? loaiDoiTuong = null, int? maDoiTuong = null,
        string? chiTiet = null, int? maNguoiDung = null, int ketQua = 200, string? phien = null)
    {
        try
        {
            var nguCanh = _http.HttpContext;

            int? maTaiKhoan = maNguoiDung;
            if (maTaiKhoan == null && nguCanh?.User.Identity?.IsAuthenticated == true
                && int.TryParse(nguCanh.User.FindFirst("sub")?.Value, out var daPhanTich))
            {
                maTaiKhoan = daPhanTich;
            }

            var ip = nguCanh?.Connection.RemoteIpAddress?.ToString();

            if (hanhDong is not ("Login" or "LoginFailed" or "LoginBlocked"))
                phien ??= nguCanh?.User.FindFirst("sid")?.Value;
            var thietBi = nguCanh?.Request.Headers.UserAgent.ToString();
            _khoDuLieu.Them(maTaiKhoan, CatChuoi(hanhDong, 50)!, CatChuoi(loaiDoiTuong, 50), maDoiTuong, CatChuoi(chiTiet, 500), CatChuoi(ip, 45), phien, CatChuoi(thietBi, 250), ketQua);
            if (nguCanh != null) nguCanh.Items["DaGhiNhatKy"] = true;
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