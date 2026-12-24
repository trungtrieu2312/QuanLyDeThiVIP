using System.Security.Claims;

namespace QuanLyDeThiVIP.BLL;

public sealed class KiemTraPhien(NguoiDungDAL nguoiDungDAL, NhatKyHoatDongDAL nhatKyHoatDongDAL)
{
    public bool HopLe(ClaimsPrincipal? user) =>
        user?.FindFirst("sid")?.Value is string phien && !nhatKyHoatDongDAL.DaDangXuat(phien)
        && int.TryParse(user.FindFirst("sub")?.Value, out var id)
        && nguoiDungDAL.LayTheoId(id) is { DaKhoa: false } nguoiDung
        && nguoiDung.TenVaiTro == user.FindFirst("role")?.Value;
}
