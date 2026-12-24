namespace QuanLyDeThiVIP.GUI;

internal static class DuongDanCu
{
    private static readonly Dictionary<string, string> Trang = new(StringComparer.OrdinalIgnoreCase)
    {
        ["/admin/dashboard.html"] = "/admin/tong-quan.html",
        ["/admin/departments.html"] = "/admin/bo-mon.html",
        ["/admin/exam-periods.html"] = "/admin/dot-thi.html",
        ["/admin/exams.html"] = "/admin/de-thi.html",
        ["/admin/history.html"] = "/admin/lich-su.html",
        ["/admin/logs.html"] = "/admin/nhat-ky.html",
        ["/admin/subjects.html"] = "/admin/mon-hoc.html",
        ["/admin/users.html"] = "/admin/nguoi-dung.html",
        ["/change-password.html"] = "/doi-mat-khau.html",
        ["/giaovien/exam-edit.html"] = "/giaovien/soan-de.html",
        ["/giaovien/exams.html"] = "/giaovien/de-thi.html",
        ["/home.html"] = "/trang-chu.html",
        ["/khaothi/printing.html"] = "/khaothi/in-de.html",
        ["/login.html"] = "/dang-nhap.html",
        ["/truongbomon/history.html"] = "/truongbomon/lich-su.html",
        ["/truongbomon/reviews.html"] = "/truongbomon/duyet-de.html",
    };

    public static Task ChuyenHuong(HttpContext context, RequestDelegate next)
    {
        var request = context.Request;
        if ((HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method))
            && Trang.TryGetValue(request.Path.Value ?? "", out var moi))
        {
            context.Response.Redirect(request.PathBase.Add(new PathString(moi)) + request.QueryString);
            return Task.CompletedTask;
        }
        return next(context);
    }
}
