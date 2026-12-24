using System.Security.Claims;

namespace QuanLyDeThiVIP.BLL;

public sealed class KiemTraPhien(NguoiDungRepository taiKhoan, NhatKyHoatDongRepository nhatKy)
{
    public bool HopLe(ClaimsPrincipal? user) =>
        user?.FindFirst("sid")?.Value is string phien && !nhatKy.DaDangXuat(phien)
        && int.TryParse(user.FindFirst("sub")?.Value, out var id)
        && taiKhoan.LayTheoId(id) is { DaKhoa: false } nguoiDung
        && nguoiDung.TenVaiTro == user.FindFirst("role")?.Value;
}
