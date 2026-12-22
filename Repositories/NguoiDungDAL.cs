using MySql.Data.MySqlClient;
using QuanLyDeThiAPI.Models;

namespace QuanLyDeThiAPI.Repositories;

public class NguoiDungDAL
{
    private readonly TroGiupCSDL _db;

    public NguoiDungDAL(TroGiupCSDL db)
    {
        _db = db;
    }

    private const string SelectSql =
        "SELECT u.id, u.full_name, u.email, u.password_hash, u.role_id, u.department_id, " +
        "u.is_locked, u.must_change_password, u.last_login_at, u.created_at, u.updated_at, " +
        "r.name AS role_name " +
        "FROM nguoi_dung u JOIN vai_tro r ON r.id = u.role_id ";

    public NguoiDung? LayTheoEmail(string email)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand(SelectSql + "WHERE u.email = @email", conn);
        cmd.Parameters.AddWithValue("@email", email);   // tham số: chống SQL Injection
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? Map(reader) : null;
    }

    public NguoiDung? LayTheoId(int id)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand(SelectSql + "WHERE u.id = @id", conn);
        cmd.Parameters.AddWithValue("@id", id);
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? Map(reader) : null;
    }

    public int Dem()
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand("SELECT COUNT(*) FROM nguoi_dung", conn);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void CapNhatLanDangNhapCuoi(int id)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand("UPDATE nguoi_dung SET last_login_at = NOW() WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }

    // Thêm user, trả về id vừa tạo. Truyền tên vai trò (Admin, GiaoVien...) thay vì role_id.
    public int Them(string fullName, string email, string passwordHash, string roleName, int? departmentId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand(
            "INSERT INTO nguoi_dung (full_name, email, password_hash, role_id, department_id) " +
            "VALUES (@fullName, @email, @hash, (SELECT id FROM vai_tro WHERE name = @role), @dep); " +
            "SELECT LAST_INSERT_ID();", conn);
        cmd.Parameters.AddWithValue("@fullName", fullName);
        cmd.Parameters.AddWithValue("@email", email);
        cmd.Parameters.AddWithValue("@hash", passwordHash);
        cmd.Parameters.AddWithValue("@role", roleName);
        cmd.Parameters.AddWithValue("@dep", (object?)departmentId ?? DBNull.Value);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    private static NguoiDung Map(MySqlDataReader r)
    {
        int dep = r.GetOrdinal("department_id");
        int last = r.GetOrdinal("last_login_at");

        return new NguoiDung
        {
            Id = r.GetInt32("id"),
            FullName = r.GetString("full_name"),
            Email = r.GetString("email"),
            PasswordHash = r.GetString("password_hash"),
            RoleId = r.GetInt32("role_id"),
            DepartmentId = r.IsDBNull(dep) ? null : r.GetInt32(dep),
            IsLocked = r.GetBoolean("is_locked"),
            MustChangePassword = r.GetBoolean("must_change_password"),
            LastLoginAt = r.IsDBNull(last) ? null : r.GetDateTime(last),
            CreatedAt = r.GetDateTime("created_at"),
            UpdatedAt = r.GetDateTime("updated_at"),
            RoleName = r.GetString("role_name")
        };
    }


    // Tìm kiếm + lọc. Tham số nào null thì bỏ qua điều kiện đó.
    public List<NguoiDung> Search(string? keyword, string? role, int? departmentId)
    {
        var list = new List<NguoiDung>();
        var sql = SelectSql + "WHERE 1 = 1 ";

        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand { Connection = conn };

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            sql += "AND (u.full_name LIKE @kw OR u.email LIKE @kw) ";
            cmd.Parameters.AddWithValue("@kw", "%" + keyword.Trim() + "%");
        }
        if (!string.IsNullOrWhiteSpace(role))
        {
            sql += "AND r.name = @role ";
            cmd.Parameters.AddWithValue("@role", role);
        }
        if (departmentId.HasValue)
        {
            sql += "AND u.department_id = @dep ";
            cmd.Parameters.AddWithValue("@dep", departmentId.Value);
        }

        cmd.CommandText = sql + "ORDER BY u.id";
        using var reader = cmd.ExecuteReader();
        while (reader.Read()) list.Add(Map(reader));
        return list;
    }

    public bool EmailDaTonTai(string email)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand("SELECT COUNT(*) FROM nguoi_dung WHERE email = @email", conn);
        cmd.Parameters.AddWithValue("@email", email);
        return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
    }

    public List<VaiTro> LayDanhSachVaiTro()
    {
        var list = new List<VaiTro>();
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand("SELECT id, name, description FROM vai_tro ORDER BY id", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            int desc = r.GetOrdinal("description");
            list.Add(new VaiTro
            {
                Id = r.GetInt32("id"),
                Name = r.GetString("name"),
                Description = r.IsDBNull(desc) ? null : r.GetString(desc)
            });
        }
        return list;
    }

    public void Sua(int id, string fullName, string roleName, int? departmentId)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand(
            "UPDATE nguoi_dung SET full_name = @name, " +
            "role_id = (SELECT id FROM vai_tro WHERE name = @role), " +
            "department_id = @dep WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("@name", fullName);
        cmd.Parameters.AddWithValue("@role", roleName);
        cmd.Parameters.AddWithValue("@dep", (object?)departmentId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }

    public void SetLocked(int id, bool locked)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand("UPDATE nguoi_dung SET is_locked = @l WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("@l", locked);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }

    public void DatMatKhau(int id, string passwordHash, bool mustChange)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand(
            "UPDATE nguoi_dung SET password_hash = @h, must_change_password = @m WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("@h", passwordHash);
        cmd.Parameters.AddWithValue("@m", mustChange);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }
}