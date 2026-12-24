namespace QuanLyDeThiVIP.BLL;

public enum TrangThaiXuLy
{
    ThanhCong, DaTao, KhongNoiDung, KhongHopLe, ChuaDangNhap, TuChoi, KhongTimThay, XungDot, Loi, Tep
}

public sealed record KetQua(TrangThaiXuLy TrangThai, object? DuLieu = null, int? Id = null)
{
    public static KetQua ThanhCong(object? data = null) => new(TrangThaiXuLy.ThanhCong, data);
    public static KetQua DaTao(int id, object? data) => new(TrangThaiXuLy.DaTao, data, id);
    public static KetQua KhongNoiDung() => new(TrangThaiXuLy.KhongNoiDung);
    public static KetQua KhongHopLe(object? data = null) => new(TrangThaiXuLy.KhongHopLe, data);
    public static KetQua ChuaDangNhap(object? data = null) => new(TrangThaiXuLy.ChuaDangNhap, data);
    public static KetQua TuChoi(object? data = null) => new(TrangThaiXuLy.TuChoi, data);
    public static KetQua KhongTimThay(object? data = null) => new(TrangThaiXuLy.KhongTimThay, data);
    public static KetQua XungDot(object? data = null) => new(TrangThaiXuLy.XungDot, data);
    public static KetQua Loi(object data) => new(TrangThaiXuLy.Loi, data);
    public static KetQua Pdf(byte[] bytes, string? ten = null, bool xem = false) =>
        new(TrangThaiXuLy.Tep, new TepPdf(bytes, ten, xem));
}

public record TepPdf(byte[] DuLieu, string? TenTep, bool XemTrucTiep);
