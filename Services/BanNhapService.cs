using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Services;
using System.Text.Json;

namespace QuanLyDeThiAPI.Services;

public class BanNhapService(BanNhapRepository kho, PhanQuyenService quyen, DeThiRepository de)
{
    public object Doc(int id)
    {
        if (id != 0 && de.LayTheoId(id)?.NguoiTao != quyen.Toi) throw new LoiNghiepVu("Không tìm thấy đề", 404);
        return kho.Doc(quyen.Toi, id);
    }
    public object Luu(int id, Nhap n)
    {
        bool xoa = n.Data.ValueKind == JsonValueKind.Null;
        if (id < 0 || n.Lan < 0 || (!xoa && n.Data.ValueKind != JsonValueKind.Object))
            throw new LoiNghiepVu("Dữ liệu nháp không hợp lệ");
        string? s = xoa ? null : n.Data.GetRawText();
        if (s?.Length > 6000000) throw new LoiNghiepVu("Bản nháp quá lớn");
        if (!kho.Luu(quyen.Toi, id, n, s)) throw new LoiNghiepVu("Đề hoặc bản nháp đã thay đổi. Nội dung trong tab vẫn được giữ.", 409);
        return new { lan = n.Lan + 1 };
    }
    public object LichSu(int id, int? so)
    {
        if (de.LayTheoId(id)?.NguoiTao != quyen.Toi) throw new LoiNghiepVu("Không tìm thấy đề", 404);
        return so.HasValue ? de.BanCu(id, so.Value) ?? throw new LoiNghiepVu("Không tìm thấy phiên bản", 404) : kho.Moc(id);
    }
}
