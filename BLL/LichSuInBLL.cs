namespace QuanLyDeThiVIP.BLL;

public sealed class LichSuInBLL(
    DeThiDAL deThiDAL)
{
    public KetQua TraCuu(string? tuKhoa, int trang = 1)
    {
        if (trang is < 1 or > 1000000) return KetQua.KhongHopLe();
        return KetQua.ThanhCong(deThiDAL.LichSuIn(tuKhoa?.Trim() ?? "", trang));
    }
}
