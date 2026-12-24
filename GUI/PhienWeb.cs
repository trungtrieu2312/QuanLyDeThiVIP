namespace QuanLyDeThiVIP.GUI;

public sealed class PhienWeb(IHttpContextAccessor accessor) : IPhienLamViec
{
    private HttpContext HienTai => accessor.HttpContext ?? throw new InvalidOperationException("Thiếu yêu cầu web.");
    public System.Security.Claims.ClaimsPrincipal User => HienTai.User;
    public string? DiaChiIP => HienTai.Connection.RemoteIpAddress?.ToString();
    public string? ThietBi => HienTai.Request.Headers.UserAgent.ToString();
    public void DaGhiNhatKy() => HienTai.Items["DaGhiNhatKy"] = true;
}
