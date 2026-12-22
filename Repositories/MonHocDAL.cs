using MySql.Data.MySqlClient;
using QuanLyDeThiAPI.Models;

namespace QuanLyDeThiAPI.Repositories;

public class MonHocDAL
{
    private readonly TroGiupCSDL _db;

    public MonHocDAL(TroGiupCSDL db)
    {
        _db = db;
    }

    private const string SelectSql =
        "SELECT s.id, s.code, s.name, s.department_id, s.is_active, s.created_at, " +
        "d.name AS department_name " +
        "FROM mon_hoc s JOIN bo_mon d ON d.id = s.department_id ";

    public List<MonHoc> GetAll(int? departmentId, bool onlyActive, string? keyword)
    {
        var list = new List<MonHoc>();
        var sql = SelectSql + "WHERE 1 = 1 ";

        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand { Connection = conn };

        if (departmentId.HasValue)
        {
            sql += "AND s.department_id = @dep ";
            cmd.Parameters.AddWithValue("@dep", departmentId.Value);
        }
        if (onlyActive) sql += "AND s.is_active = 1 ";
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            sql += "AND (s.code LIKE @kw OR s.name LIKE @kw) ";
            cmd.Parameters.AddWithValue("@kw", "%" + keyword.Trim() + "%");
        }

        cmd.CommandText = sql + "ORDER BY s.code";
        using var reader = cmd.ExecuteReader();
        while (reader.Read()) list.Add(Map(reader));
        return list;
    }

    public MonHoc? GetById(int id)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand(SelectSql + "WHERE s.id = @id", conn);
        cmd.Parameters.AddWithValue("@id", id);
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? Map(reader) : null;
    }

    public bool CodeExists(string code, int? excludeId = null)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand(
            "SELECT COUNT(*) FROM mon_hoc WHERE code = @code AND (@ex IS NULL OR id <> @ex)", conn);
        cmd.Parameters.AddWithValue("@code", code);
        cmd.Parameters.AddWithValue("@ex", (object?)excludeId ?? DBNull.Value);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    public int Insert(string code, string name, int departmentId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand(
            "INSERT INTO mon_hoc (code, name, department_id) VALUES (@code, @name, @dep); " +
            "SELECT LAST_INSERT_ID();", conn);
        cmd.Parameters.AddWithValue("@code", code);
        cmd.Parameters.AddWithValue("@name", name);
        cmd.Parameters.AddWithValue("@dep", departmentId);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Update(int id, string code, string name, int departmentId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand(
            "UPDATE mon_hoc SET code = @code, name = @name, department_id = @dep WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("@code", code);
        cmd.Parameters.AddWithValue("@name", name);
        cmd.Parameters.AddWithValue("@dep", departmentId);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }

    public void SetActive(int id, bool active)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand("UPDATE mon_hoc SET is_active = @a WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("@a", active);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }

    private static MonHoc Map(MySqlDataReader r) => new()
    {
        Id = r.GetInt32("id"),
        Code = r.GetString("code"),
        Name = r.GetString("name"),
        DepartmentId = r.GetInt32("department_id"),
        DepartmentName = r.GetString("department_name"),
        IsActive = r.GetBoolean("is_active"),
        CreatedAt = r.GetDateTime("created_at")
    };
}