using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Services;
using System.Text.Json;

namespace QuanLyDeThiAPI.Services;

public class NganHangService(NganHangRepository kho, PhanQuyenService quyen)
{
    public void KiemTra(int mon)
    {
        if (!quyen.Duoc(mon)) throw new LoiNghiepVu("Không có quyền trên môn học này", 403);
    }
    public object Trang(int mon, LocCauHoi loc)
    {
        KiemTra(mon);
        if (loc.Co is not (20 or 50 or 100) || loc.Trang < 1 || loc.Tim?.Length > 200) throw new LoiNghiepVu("Bộ lọc không hợp lệ");
        if (loc.TrangThai is not (null or "" or "Private" or "Shared" or "Pending"))
            throw new LoiNghiepVu("Trạng thái không hợp lệ.");
        return kho.Trang(mon, loc);
    }
    public void ThemChuong(int mon, string ten)
    {
        KiemTra(mon);
        if (ten.Trim().Length is 0 or > 150) throw new LoiNghiepVu("Nhập tên chương tối đa 150 ký tự");
        if (!kho.ThemChuong(mon, ten)) throw new LoiNghiepVu("Chương đã tồn tại", 409);
    }
    public void DoiTen(int mon, int id, string ten)
    {
        KiemTra(mon);
        if (ten.Trim().Length is 0 or > 150) throw new LoiNghiepVu("Nhập tên chương tối đa 150 ký tự");
        if (!kho.DoiTen(mon, id, ten)) throw new LoiNghiepVu("Chương không tồn tại hoặc tên đã được dùng.", 409);
    }
    public string[] Chuong(int mon) { KiemTra(mon); return kho.Chuong(mon); }
    public int[] Trung(int mon, string[] ds)
    {
        KiemTra(mon);
        if (ds.Length > 1000) throw new LoiNghiepVu("Tối đa 1.000 câu");
        return kho.Trung(mon, ds);
    }
    public List<YeuCauCauHoi> Chon(int mon, int[] ds)
    {
        KiemTra(mon);
        if (ds.Length is 0 or > 500) throw new LoiNghiepVu("Chọn 1–500 câu");
        return kho.Chon(mon, ds);
    }
    public void Luu(int mon, List<Dong> ds)
    {
        KiemTra(mon);
        if (ds.Count is 0 or > 1000) throw new LoiNghiepVu("Chọn 1–1.000 câu");
        foreach (var d in ds)
        {
            d.Cau.Nguon = null; d.Cau.Nhom = 0; d.Cau.DoanChung = null; d.Cau.TronNhom = false;
            var loi = TaoDeService.Loi(d.Cau);
            if (loi != null || d.Muc is < 1 or > 4) throw new LoiNghiepVu(loi ?? "Mức nhận thức không hợp lệ");
        }
        kho.Luu(mon, ds);
    }
    public void Duyet(int mon, int id, string den, int lan)
    {
        KiemTra(mon);
        bool duyet = den is "Shared" or "Private";
        if (duyet ? !quyen.Truong : !quyen.GiaoVien || den is not ("Pending" or "Archived")) throw new LoiNghiepVu("Không có quyền", 403);
        if (!kho.Doi(mon, id, den, lan, duyet)) throw new LoiNghiepVu("Câu đã thay đổi. Hãy tải lại.", 409);
    }
}
