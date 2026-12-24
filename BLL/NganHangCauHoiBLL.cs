using System.Text.Json;

namespace QuanLyDeThiVIP.BLL;

public class NganHangCauHoiBLL(NganHangCauHoiDAL nganHangCauHoiDAL, PhanQuyenBLL phanQuyenBLL)
{
    public void KiemTra(int mon)
    {
        if (!phanQuyenBLL.Duoc(mon)) throw new LoiNghiepVu("Không có quyền trên môn học này", 403);
    }
    public object Trang(int mon, LocCauHoiDTO loc)
    {
        KiemTra(mon);
        if (loc.Co is not (20 or 50 or 100) || loc.Trang < 1 || loc.Tim?.Length > 200) throw new LoiNghiepVu("Bộ lọc không hợp lệ");
        if (loc.TrangThai is not (null or "" or "Private" or "Shared" or "Pending"))
            throw new LoiNghiepVu("Trạng thái không hợp lệ.");
        return nganHangCauHoiDAL.Trang(mon, loc);
    }
    public void ThemChuong(int mon, string ten)
    {
        KiemTra(mon);
        if (ten.Trim().Length is 0 or > 150) throw new LoiNghiepVu("Nhập tên chương tối đa 150 ký tự");
        if (!nganHangCauHoiDAL.ThemChuong(mon, ten)) throw new LoiNghiepVu("Chương đã tồn tại", 409);
    }
    public void DoiTen(int mon, int id, string ten)
    {
        KiemTra(mon);
        if (ten.Trim().Length is 0 or > 150) throw new LoiNghiepVu("Nhập tên chương tối đa 150 ký tự");
        if (!nganHangCauHoiDAL.DoiTen(mon, id, ten)) throw new LoiNghiepVu("Chương không tồn tại hoặc tên đã được dùng.", 409);
    }
    public string[] Chuong(int mon) { KiemTra(mon); return nganHangCauHoiDAL.Chuong(mon); }
    public int[] Trung(int mon, string[] ds)
    {
        KiemTra(mon);
        if (ds.Length > 1000) throw new LoiNghiepVu("Tối đa 1.000 câu");
        return nganHangCauHoiDAL.Trung(mon, ds);
    }
    public List<YeuCauCauHoiDTO> Chon(int mon, int[] ds)
    {
        KiemTra(mon);
        if (ds.Length is 0 or > 500) throw new LoiNghiepVu("Chọn 1–500 câu");
        return nganHangCauHoiDAL.Chon(mon, ds);
    }
    public void Luu(int mon, List<DongCauHoiDTO> ds)
    {
        KiemTra(mon);
        if (ds.Count is 0 or > 1000) throw new LoiNghiepVu("Chọn 1–1.000 câu");
        foreach (var d in ds)
        {
            d.Cau.Nguon = null; d.Cau.Nhom = 0; d.Cau.DoanChung = null; d.Cau.TronNhom = false;
            d.Cau.Diem = 1; // Điểm nhập trực tiếp chỉ dùng cho đề thi.
            var loi = TaoDeBLL.Loi(d.Cau);
            if (loi != null) throw new LoiNghiepVu(loi);
        }
        nganHangCauHoiDAL.Luu(mon, ds);
    }
    public void Duyet(int mon, int id, string den, int lan)
    {
        KiemTra(mon);
        bool duyet = den is "Shared" or "Private";
        if (duyet ? !phanQuyenBLL.Truong : !phanQuyenBLL.GiaoVien || den is not ("Pending" or "Archived")) throw new LoiNghiepVu("Không có quyền", 403);
        if (!nganHangCauHoiDAL.Doi(mon, id, den, lan, duyet)) throw new LoiNghiepVu("Câu đã thay đổi. Hãy tải lại.", 409);
    }
}
