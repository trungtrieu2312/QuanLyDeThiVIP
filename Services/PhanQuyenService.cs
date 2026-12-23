using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Models;

namespace QuanLyDeThiAPI.Services;

public sealed class PhanQuyenService(IHttpContextAccessor http, NguoiDungRepository users, BoMonRepository boMon, MonHocRepository mon) : IAuthorizationFilter
{
    private System.Security.Claims.ClaimsPrincipal User => http.HttpContext!.User;
    public int Toi => int.Parse(User.FindFirst("sub")!.Value);
    public bool Truong => User.IsInRole("TruongBoMon");
    public bool GiaoVien => User.IsInRole("GiaoVien");
    public bool Admin => User.IsInRole("Admin");
    public bool CaTruong => Admin || User.IsInRole("KhaoThi");
    private int? boMonHienTai;
    public int BoMon => boMonHienTai ??= users.LayTheoId(Toi)?.MaBoMon ?? -1;
    public bool Duoc(int id) => mon.LayTheoId(id) is { DangHoatDong: true } m && m.MaBoMon == BoMon;
    public bool XemMa(DeThi d, bool chiDanhSach) => GiaoVien ? d.NguoiTao == Toi && BoMon == d.MaBoMon :
        Truong ? BoMon == d.MaBoMon && d.TrangThai != "Draft" :
        User.IsInRole("KhaoThi") && chiDanhSach && d.TrangThai is "Approved" or "ReadyToPrint" or "Printed";

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        if (Truong && (BoMon <= 0 || boMon.LayTheoId(BoMon)?.MaTruongBoMon != Toi))
            context.Result = new ForbidResult();
    }
}

public class LoiNghiepVu(string message, int ma = 400) : Exception(message)
{
    public int Ma { get; } = ma;
}
public class LoiNghiepVuFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not LoiNghiepVu e) return;
        context.Result = new ObjectResult(new { message = e.Message }) { StatusCode = e.Ma };
        context.ExceptionHandled = true;
    }
}
