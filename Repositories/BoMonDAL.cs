using MySql.Data.MySqlClient;
using QuanLyDeThiAPI.Models;

namespace QuanLyDeThiAPI.Repositories;

public class BoMonDAL
{
    private readonly TroGiupCSDL _db;

    public BoMonDAL(TroGiupCSDL db)
    {
        _db = db;
    }

    private const string SelectSql =
        "SELECT d.id, d.code, d.name, d.head_user_id, d.is_active, d.created_at, " +
        "u.full_name AS head_user_name " +
        "FROM bo_mon d LEFT JOIN nguoi_dung u ON u.id = d.head_user_id ";

    public List<BoMon> LayTatCa(bool onlyActive = false)
    {
        var list = new List<BoMon>();
        using var conn = _db.CreateConnection();
        var sql = SelectSql + (onlyActive ? "WHERE d.is_active = 1 " : "") + "ORDER BY d.name";
        using var cmd = new MySqlCommand(sql, conn);
        using var reader = cmd.ExecuteReader();
        while (reader.Read()) list.Add(Map(reader));
        return list;
    }

    public BoMon? LayTheoId(int id)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand(SelectSql + "WHERE d.id = @id", conn);
        cmd.Parameters.AddWithValue("@id", id);
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? Map(reader) : null;
    }

    public bool TonTai(int id)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand("SELECT COUNT(*) FROM bo_mon WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("@id", id);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    // excludeId: khi sửa, bỏ qua chính bản ghi đang sửa
    public bool MaDaTonTai(string code, int? excludeId = null)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand(
            "SELECT COUNT(*) FROM bo_mon WHERE code = @code AND (@ex IS NULL OR id <> @ex)", conn);
        cmd.Parameters.AddWithValue("@code", code);
        cmd.Parameters.AddWithValue("@ex", (object?)excludeId ?? DBNull.Value);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    public bool HasActiveSubjects(int id)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand(
            "SELECT COUNT(*) FROM mon_hoc WHERE department_id = @id AND is_active = 1", conn);
        cmd.Parameters.AddWithValue("@id", id);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    public int Them(string code, string name)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand(
            "INSERT INTO bo_mon (code, name) VALUES (@code, @name); SELECT LAST_INSERT_ID();", conn);
        cmd.Parameters.AddWithValue("@code", code);
        cmd.Parameters.AddWithValue("@name", name);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Sua(int id, string code, string name)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand(
            "UPDATE bo_mon SET code = @code, name = @name WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("@code", code);
        cmd.Parameters.AddWithValue("@name", name);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }

    public void SetActive(int id, bool active)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand("UPDATE bo_mon SET is_active = @a WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("@a", active);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }

    // userId = null nghĩa là bỏ gán Trưởng bộ môn
    public void SetHead(int departmentId, int? userId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand(
            "UPDATE bo_mon SET head_user_id = @u WHERE id = @d", conn);
        cmd.Parameters.AddWithValue("@u", (object?)userId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@d", departmentId);
        cmd.ExecuteNonQuery();
    }

    private static BoMon Map(MySqlDataReader r)
    {
        int head = r.GetOrdinal("head_user_id");
        int headName = r.GetOrdinal("head_user_name");

        return new BoMon
        {
            Id = r.GetInt32("id"),
            Code = r.GetString("code"),
            Name = r.GetString("name"),
            HeadUserId = r.IsDBNull(head) ? null : r.GetInt32(head),
            HeadUserName = r.IsDBNull(headName) ? null : r.GetString(headName),
            IsActive = r.GetBoolean("is_active"),
            CreatedAt = r.GetDateTime("created_at")
        };
    }
}