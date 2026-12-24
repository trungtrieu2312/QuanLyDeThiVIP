namespace QuanLyDeThiVIP.BLL;

public sealed class PhanQuyenBLL(IPhienLamViec phien, NguoiDungDAL nguoiDungDAL, BoMonDAL boMonDAL, MonHocDAL monHocDAL) : IPhamViTruyVan
{
    private System.Security.Claims.ClaimsPrincipal User => phien.User;
    public int Toi => int.Parse(User.FindFirst("sub")!.Value);
    public bool Truong => User.IsInRole("TruongBoMon");
    public bool GiaoVien => User.IsInRole("GiaoVien");
    public bool Admin => User.IsInRole("Admin");
    public bool CaTruong => Admin || User.IsInRole("KhaoThi");
    private int? boMonHienTai;
    public int BoMon => boMonHienTai ??= nguoiDungDAL.LayTheoId(Toi)?.MaBoMon ?? -1;
    public bool Duoc(int id) => monHocDAL.LayTheoId(id) is { DangHoatDong: true } m && m.MaBoMon == BoMon;
    public bool XemMa(DeThiDTO d, bool chiDanhSach) => GiaoVien ? d.NguoiTao == Toi && BoMon == d.MaBoMon :
        Truong ? BoMon == d.MaBoMon && d.TrangThai != "Draft" :
        User.IsInRole("KhaoThi") && chiDanhSach && d.TrangThai is "Approved" or "ReadyToPrint" or "Printed";

    public bool PhanCongHopLe() => !Truong || (BoMon > 0 && boMonDAL.LayTheoId(BoMon)?.MaTruongBoMon == Toi);
}
