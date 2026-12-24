global using QuanLyDeThiVIP.DTO;

namespace QuanLyDeThiVIP.DAL;

// BLL xác định phạm vi cho mỗi yêu cầu. DAL dùng các giá trị này để lọc truy vấn.
public interface IPhamViTruyVan
{
    int Toi { get; }
    int BoMon { get; }
    bool Truong { get; }
    bool GiaoVien { get; }
    bool Admin { get; }
    bool CaTruong { get; }
}
