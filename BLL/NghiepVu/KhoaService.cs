namespace QuanLyDeThiVIP.BLL;

public sealed class KhoaService(
    KhoaRepository khoa,
    GhiNhatKy nhatKy)
{
    public KetQua DanhSach() => KetQua.ThanhCong(khoa.LayTatCa());

    public KetQua Them(YeuCauKhoa duLieu) => Luu(null, duLieu);

    public KetQua Sua(int id, YeuCauKhoa duLieu) => Luu(id, duLieu);

    private KetQua Luu(int? id, YeuCauKhoa duLieu)
    {
        if (!khoa.Luu(id, duLieu.Ma.Trim().ToUpperInvariant(), duLieu.Ten.Trim())) return KetQua.KhongTimThay();
        nhatKy.Ghi("LuuKhoa", "Khoa", id, duLieu.Ma);
        return KetQua.ThanhCong(new { message = "Đã lưu khoa" });
    }

    public KetQua DatHoatDong(int id, bool bat)
    {
        if (!khoa.DatHoatDong(id, bat))
            return KetQua.XungDot(new { message = "Hãy chuyển hoặc ẩn các bộ môn đang hoạt động trước khi ẩn khoa." });
        nhatKy.Ghi("TrangThaiKhoa", "Khoa", id, bat ? "Kích hoạt" : "Ẩn khoa");
        return KetQua.ThanhCong(new { message = "Đã cập nhật trạng thái khoa" });
    }
}
