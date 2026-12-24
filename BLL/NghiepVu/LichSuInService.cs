namespace QuanLyDeThiVIP.BLL;

public sealed class LichSuInService(
    DeThiRepository deThi)
{
    public KetQua TraCuu(string? tuKhoa, int trang = 1)
    {
        if (trang is < 1 or > 1000000) return KetQua.KhongHopLe();
        return KetQua.ThanhCong(deThi.LichSuIn(tuKhoa?.Trim() ?? "", trang));
    }
}
