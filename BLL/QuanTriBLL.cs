namespace QuanLyDeThiVIP.BLL;

public sealed class QuanTriBLL(
    DeThiDAL _deThiDAL,
    NhatKyHoatDongDAL _nhatKyHoatDongDAL,
    ThongKeDAL _thongKeDAL)
{
    // ===== XEM TOÀN BỘ ĐỀ THI (chỉ xem, không sửa) =====
    public KetQua LayDanhSachDeThi(string? tuKhoa, int? maMonHoc,
        int? maDotThi, string? trangThai,
        int? maBoMon, int? nguoiTao)
    {
        return KetQua.ThanhCong(_deThiDAL.TimKiem(nguoiTao, tuKhoa, maMonHoc, maDotThi, trangThai, maBoMon: maBoMon));
    }

    public KetQua LayDeThi(int id)
    {
        var deThi = _deThiDAL.LayTheoId(id);
        return deThi == null ? KetQua.KhongTimThay(new { message = "Không tìm thấy đề thi" }) : KetQua.ThanhCong(deThi);
    }

    public KetQua LayLichSuDeThi(int id)
    {
        if (_deThiDAL.LayTheoId(id) == null) return KetQua.KhongTimThay(new { message = "Không tìm thấy đề thi" });
        return KetQua.ThanhCong(_deThiDAL.LayLichSu(id));
    }

    // ===== LỊCH SỬ XỬ LÝ TOÀN HỆ THỐNG =====
    public KetQua LayLichSu(int? maDeThi, int? maNguoiDung,
        string? hanhDong, string? trangThai,
        DateTime? tu, DateTime? den,
        int trang = 1, int kichThuocTrang = 20)
    {
        if (tu.HasValue && den.HasValue && tu > den)
            return KetQua.KhongHopLe(new { message = "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc" });

        return KetQua.ThanhCong(_deThiDAL.TimLichSu(maDeThi, maNguoiDung, hanhDong, trangThai, tu, den, trang, kichThuocTrang));
    }

    // ===== NHẬT KÝ HOẠT ĐỘNG =====
    public KetQua LayNhatKy(int? maNguoiDung, string? hanhDong,
        string? tuKhoa, DateTime? tu, DateTime? den,
        int trang = 1, int kichThuocTrang = 20, bool dangNhap = false, string? ketQua = null)
    {
        if (tu.HasValue && den.HasValue && tu > den)
            return KetQua.KhongHopLe(new { message = "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc" });

        return KetQua.ThanhCong(_nhatKyHoatDongDAL.TimKiem(maNguoiDung, hanhDong, tuKhoa, tu, den, trang, kichThuocTrang, dangNhap, ketQua));
    }

    // Các loại hành động đã có trong nhật ký (để làm ô chọn lọc)
    public KetQua LayHanhDongNhatKy()
    {
        return KetQua.ThanhCong(_nhatKyHoatDongDAL.LayHanhDong());
    }

    // ===== THỐNG KÊ TỔNG QUAN =====
    public KetQua LayThongKe()
    {
        return KetQua.ThanhCong(_thongKeDAL.LayThongKe());
    }
}
