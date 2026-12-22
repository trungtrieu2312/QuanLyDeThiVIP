using QuanLyDeThiAPI.Repositories;

namespace QuanLyDeThiAPI.Services;

public class GhiNhatKy
{
    private readonly NhatKyHoatDongDAL _repo;
    private readonly IHttpContextAccessor _http;
    private readonly ILogger<GhiNhatKy> _logger;

    public GhiNhatKy(NhatKyHoatDongDAL repo, IHttpContextAccessor http, ILogger<GhiNhatKy> logger)
    {
        _repo = repo;
        _http = http;
        _logger = logger;
    }

    // userId: truyền vào khi người dùng chưa đăng nhập (ví dụ lúc đăng nhập). Bỏ trống thì lấy từ token.
    public void Log(string action, string? entityType = null, int? entityId = null,
        string? detail = null, int? userId = null)
    {
        try
        {
            var ctx = _http.HttpContext;

            int? uid = userId;
            if (uid == null && ctx?.User.Identity?.IsAuthenticated == true
                && int.TryParse(ctx.User.FindFirst("sub")?.Value, out var parsed))
            {
                uid = parsed;
            }

            var ip = ctx?.Connection.RemoteIpAddress?.ToString();

            _repo.Insert(uid, Cut(action, 50)!, Cut(entityType, 50), entityId, Cut(detail, 500), Cut(ip, 45));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Không ghi được nhật ký hoạt động");
        }
    }

    // Cột trong CSDL có giới hạn độ dài, cắt bớt để không bị lỗi khi chuỗi quá dài
    private static string? Cut(string? s, int max) =>
        s == null || s.Length <= max ? s : s[..max];
}