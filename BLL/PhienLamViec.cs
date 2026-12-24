using System.Security.Claims;

namespace QuanLyDeThiVIP.BLL;

public interface IPhienLamViec
{
    ClaimsPrincipal User { get; }
    string? DiaChiIP { get; }
    string? ThietBi { get; }
    void DaGhiNhatKy();
}
