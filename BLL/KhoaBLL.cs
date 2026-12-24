namespace QuanLyDeThiVIP.BLL;

public sealed class KhoaBLL(
    KhoaDAL khoaDAL,
    GhiNhatKy nhatKy)
{
    public KetQua DanhSach() => KetQua.ThanhCong(khoaDAL.LayTatCa());

    public KetQua Them(YeuCauKhoaDTO duLieu) => Luu(null, duLieu);

    public KetQua Sua(int id, YeuCauKhoaDTO duLieu) => Luu(id, duLieu);

    private KetQua Luu(int? id, YeuCauKhoaDTO duLieu)
    {
        if (!khoaDAL.Luu(id, duLieu.Ma.Trim().ToUpperInvariant(), duLieu.Ten.Trim())) return KetQua.KhongTimThay();
        nhatKy.Ghi("LuuKhoa", "Khoa", id, duLieu.Ma);
        return KetQua.ThanhCong(new { message = "Đã lưu khoa" });
    }

    public KetQua DatHoatDong(int id, bool bat)
    {
        if (!khoaDAL.DatHoatDong(id, bat))
            return KetQua.XungDot(new { message = "Hãy chuyển hoặc ẩn các bộ môn đang hoạt động trước khi ẩn khoa." });
        nhatKy.Ghi("TrangThaiKhoa", "Khoa", id, bat ? "Kích hoạt" : "Ẩn khoa");
        return KetQua.ThanhCong(new { message = "Đã cập nhật trạng thái khoa" });
    }
}
