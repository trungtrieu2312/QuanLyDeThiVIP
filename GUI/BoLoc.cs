using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace QuanLyDeThiVIP.GUI;

public sealed class BoLocPhanQuyen(PhanQuyenBLL phanQuyenBLL) : IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        if (!phanQuyenBLL.PhanCongHopLe()) context.Result = new ForbidResult();
    }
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
