using MySql.Data.MySqlClient;
using QuanLyDeThiAPI.Models;

namespace QuanLyDeThiAPI.Repositories;

public class NhatKyHoatDongDAL
{
    private readonly TroGiupCSDL _db;

    public NhatKyHoatDongDAL(TroGiupCSDL db)
    {
        _db = db;
    }

    public void Insert(int? userId, string action, string? entityType, int? entityId, string? detail, string? ip)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand(
            "INSERT INTO nhat_ky_hoat_dong (user_id, action, entity_type, entity_id, detail, ip_address) " +
            "VALUES (@user, @action, @type, @entity, @detail, @ip)", conn);
        cmd.Parameters.AddWithValue("@user", (object?)userId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@action", action);
        cmd.Parameters.AddWithValue("@type", (object?)entityType ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@entity", (object?)entityId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@detail", (object?)detail ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ip", (object?)ip ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    // Danh sách loại hành động đã có, để đổ vào ô lọc
    public List<string> GetActions()
    {
        var list = new List<string>();
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand("SELECT DISTINCT action FROM nhat_ky_hoat_dong ORDER BY action", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read()) list.Add(r.GetString(0));
        return list;
    }

    public KetQuaPhanTrang<NhatKyHoatDong> Search(int? userId, string? action, string? keyword,
        DateTime? from, DateTime? to, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        const string baseSql = "FROM nhat_ky_hoat_dong l LEFT JOIN nguoi_dung u ON u.id = l.user_id ";

        using var conn = _db.CreateConnection();

        // Gắn điều kiện lọc vào một câu lệnh; dùng cho cả câu đếm và câu lấy dữ liệu
        string BuildWhere(MySqlCommand cmd)
        {
            var where = "WHERE 1 = 1 ";
            if (userId.HasValue)
            {
                where += "AND l.user_id = @user ";
                cmd.Parameters.AddWithValue("@user", userId.Value);
            }
            if (!string.IsNullOrWhiteSpace(action))
            {
                where += "AND l.action = @action ";
                cmd.Parameters.AddWithValue("@action", action);
            }
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                where += "AND (l.detail LIKE @kw OR u.full_name LIKE @kw OR u.email LIKE @kw) ";
                cmd.Parameters.AddWithValue("@kw", "%" + keyword.Trim() + "%");
            }
            if (from.HasValue)
            {
                where += "AND l.created_at >= @from ";
                cmd.Parameters.AddWithValue("@from", from.Value.Date);
            }
            if (to.HasValue)
            {
                where += "AND l.created_at < @toEnd ";   // gồm cả ngày "to"
                cmd.Parameters.AddWithValue("@toEnd", to.Value.Date.AddDays(1));
            }
            return where;
        }

        var result = new KetQuaPhanTrang<NhatKyHoatDong> { Page = page, PageSize = pageSize };

        using (var cmd = new MySqlCommand { Connection = conn })
        {
            cmd.CommandText = "SELECT COUNT(*) " + baseSql + BuildWhere(cmd);
            result.Total = Convert.ToInt32(cmd.ExecuteScalar());
        }

        using (var cmd = new MySqlCommand { Connection = conn })
        {
            cmd.CommandText =
                "SELECT l.id, l.user_id, u.full_name, l.action, l.entity_type, l.entity_id, " +
                "l.detail, l.ip_address, l.created_at " + baseSql + BuildWhere(cmd) +
                $"ORDER BY l.id DESC LIMIT {pageSize} OFFSET {(page - 1) * pageSize}";

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                int user = r.GetOrdinal("user_id");
                int name = r.GetOrdinal("full_name");
                int type = r.GetOrdinal("entity_type");
                int entity = r.GetOrdinal("entity_id");
                int detail = r.GetOrdinal("detail");
                int ip = r.GetOrdinal("ip_address");

                result.Items.Add(new NhatKyHoatDong
                {
                    Id = r.GetInt64("id"),
                    UserId = r.IsDBNull(user) ? null : r.GetInt32(user),
                    UserName = r.IsDBNull(name) ? null : r.GetString(name),
                    Action = r.GetString("action"),
                    EntityType = r.IsDBNull(type) ? null : r.GetString(type),
                    EntityId = r.IsDBNull(entity) ? null : r.GetInt32(entity),
                    Detail = r.IsDBNull(detail) ? null : r.GetString(detail),
                    IpAddress = r.IsDBNull(ip) ? null : r.GetString(ip),
                    CreatedAt = r.GetDateTime("created_at")
                });
            }
        }

        return result;
    }
}