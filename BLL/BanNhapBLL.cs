using System.Text.Json;

namespace QuanLyDeThiVIP.BLL;

public class BanNhapBLL(BanNhapDAL banNhapDAL, PhanQuyenBLL phanQuyenBLL, DeThiDAL deThiDAL)
{
    public object Doc(int id)
    {
        if (id != 0 && deThiDAL.LayTheoId(id)?.NguoiTao != phanQuyenBLL.Toi) throw new LoiNghiepVu("Không tìm thấy đề", 404);
        return banNhapDAL.Doc(phanQuyenBLL.Toi, id);
    }
    public object Luu(int id, YeuCauLuuNhapDTO n)
    {
        bool xoa = n.Data.ValueKind == JsonValueKind.Null;
        if (id < 0 || n.Lan < 0 || (!xoa && n.Data.ValueKind != JsonValueKind.Object))
            throw new LoiNghiepVu("Dữ liệu nháp không hợp lệ");
        string? s = xoa ? null : n.Data.GetRawText();
        if (s?.Length > 6000000) throw new LoiNghiepVu("Bản nháp quá lớn");
        if (!banNhapDAL.Luu(phanQuyenBLL.Toi, id, n, s)) throw new LoiNghiepVu("Đề hoặc bản nháp đã thay đổi. Nội dung trong tab vẫn được giữ.", 409);
        return new { lan = n.Lan + 1 };
    }
    public object LichSu(int id, int? so)
    {
        if (deThiDAL.LayTheoId(id)?.NguoiTao != phanQuyenBLL.Toi) throw new LoiNghiepVu("Không tìm thấy đề", 404);
        return so.HasValue ? deThiDAL.BanCu(id, so.Value) ?? throw new LoiNghiepVu("Không tìm thấy phiên bản", 404) : banNhapDAL.Moc(id);
    }
}
