using MySql.Data.MySqlClient;
using QuanLyDeThiAPI.Models;

namespace QuanLyDeThiAPI.Repositories;

public class DotThiDAL
{
    private readonly TroGiupCSDL _db;

    public DotThiDAL(TroGiupCSDL db)
    {
        _db = db;
    }

    private const string SelectSql =
        "SELECT id, name, academic_year, semester, start_date, end_date, is_closed, created_at " +
        "FROM dot_thi ";

    public List<DotThi> LayTatCa(bool onlyOpen)
    {
        var list = new List<DotThi>();
        using var conn = _db.CreateConnection();
        var sql = SelectSql + (onlyOpen ? "WHERE is_closed = 0 " : "") + "ORDER BY academic_year DESC, semester DESC, id DESC";
        using var cmd = new MySqlCommand(sql, conn);
        using var reader = cmd.ExecuteReader();
        while (reader.Read()) list.Add(Map(reader));
        return list;
    }

    public DotThi? GetById(int id)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand(SelectSql + "WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("@id", id);
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? Map(reader) : null;
    }

    public int Insert(string name, string academicYear, int semester, DateTime? start, DateTime? end)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand(
            "INSERT INTO dot_thi (name, academic_year, semester, start_date, end_date) " +
            "VALUES (@name, @year, @sem, @start, @end); SELECT LAST_INSERT_ID();", conn);
        cmd.Parameters.AddWithValue("@name", name);
        cmd.Parameters.AddWithValue("@year", academicYear);
        cmd.Parameters.AddWithValue("@sem", semester);
        cmd.Parameters.AddWithValue("@start", (object?)start ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@end", (object?)end ?? DBNull.Value);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Update(int id, string name, string academicYear, int semester, DateTime? start, DateTime? end)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand(
            "UPDATE dot_thi SET name = @name, academic_year = @year, semester = @sem, " +
            "start_date = @start, end_date = @end WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("@name", name);
        cmd.Parameters.AddWithValue("@year", academicYear);
        cmd.Parameters.AddWithValue("@sem", semester);
        cmd.Parameters.AddWithValue("@start", (object?)start ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@end", (object?)end ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }

    public void DatTrangThaiDong(int id, bool closed)
    {
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand("UPDATE dot_thi SET is_closed = @c WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("@c", closed);
        cmd.Parameters.AddWithValue("@id", id);
        cmd.ExecuteNonQuery();
    }

    private static DotThi Map(MySqlDataReader r)
    {
        int s = r.GetOrdinal("start_date");
        int e = r.GetOrdinal("end_date");

        return new DotThi
        {
            Id = r.GetInt32("id"),
            Name = r.GetString("name"),
            AcademicYear = r.GetString("academic_year"),
            Semester = r.GetInt32("semester"),
            StartDate = r.IsDBNull(s) ? null : r.GetDateTime(s),
            EndDate = r.IsDBNull(e) ? null : r.GetDateTime(e),
            IsClosed = r.GetBoolean("is_closed"),
            CreatedAt = r.GetDateTime("created_at")
        };
    }
}