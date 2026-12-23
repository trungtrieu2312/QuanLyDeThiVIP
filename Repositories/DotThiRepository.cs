using MySql.Data.MySqlClient;
using QuanLyDeThiAPI.Models;

namespace QuanLyDeThiAPI.Repositories;

public class DotThiRepository
{
    private readonly TroGiupCSDL _csdl;

    public DotThiRepository(TroGiupCSDL csdl)
    {
        _csdl = csdl;
    }

    private const string LenhTruyVan =
        "SELECT id, name, academic_year, semester, start_date, end_date, is_closed, created_at " +
        "FROM dot_thi ";

    public List<DotThi> LayTatCa(bool chiDangMo)
    {
        var danhSach = new List<DotThi>();
        using var ketNoi = _csdl.TaoKetNoi();
        var sql = LenhTruyVan + (chiDangMo ? "WHERE is_closed = 0 " : "") + "ORDER BY academic_year DESC, semester DESC, id DESC";
        using var lenh = new MySqlCommand(sql, ketNoi);
        using var boDoc = lenh.ExecuteReader();
        while (boDoc.Read()) danhSach.Add(DocDuLieu(boDoc));
        return danhSach;
    }

    public DotThi? LayTheoId(int id)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand(LenhTruyVan + "WHERE id = @id", ketNoi);
        lenh.Parameters.AddWithValue("@id", id);
        using var boDoc = lenh.ExecuteReader();
        return boDoc.Read() ? DocDuLieu(boDoc) : null;
    }

    public int Them(string ten, string namHoc, int hocKy, DateTime? batDau, DateTime? ketThuc)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand(
            "INSERT INTO dot_thi (name, academic_year, semester, start_date, end_date) " +
            "VALUES (@name, @year, @sem, @start, @end); SELECT LAST_INSERT_ID();", ketNoi);
        lenh.Parameters.AddWithValue("@name", ten);
        lenh.Parameters.AddWithValue("@year", namHoc);
        lenh.Parameters.AddWithValue("@sem", hocKy);
        lenh.Parameters.AddWithValue("@start", (object?)batDau ?? DBNull.Value);
        lenh.Parameters.AddWithValue("@end", (object?)ketThuc ?? DBNull.Value);
        return Convert.ToInt32(lenh.ExecuteScalar());
    }

    public void CapNhat(int id, string ten, string namHoc, int hocKy, DateTime? batDau, DateTime? ketThuc)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand(
            "UPDATE dot_thi SET name = @name, academic_year = @year, semester = @sem, " +
            "start_date = @start, end_date = @end WHERE id = @id", ketNoi);
        lenh.Parameters.AddWithValue("@name", ten);
        lenh.Parameters.AddWithValue("@year", namHoc);
        lenh.Parameters.AddWithValue("@sem", hocKy);
        lenh.Parameters.AddWithValue("@start", (object?)batDau ?? DBNull.Value);
        lenh.Parameters.AddWithValue("@end", (object?)ketThuc ?? DBNull.Value);
        lenh.Parameters.AddWithValue("@id", id);
        lenh.ExecuteNonQuery();
    }

    public void DatTrangThaiDong(int id, bool daDong)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand("UPDATE dot_thi SET is_closed = @c WHERE id = @id", ketNoi);
        lenh.Parameters.AddWithValue("@c", daDong);
        lenh.Parameters.AddWithValue("@id", id);
        lenh.ExecuteNonQuery();
    }

    private static DotThi DocDuLieu(MySqlDataReader boDoc)
    {
        int s = boDoc.GetOrdinal("start_date");
        int e = boDoc.GetOrdinal("end_date");

        return new DotThi
        {
            Id = boDoc.GetInt32("id"),
            Ten = boDoc.GetString("name"),
            NamHoc = boDoc.GetString("academic_year"),
            HocKy = boDoc.GetInt32("semester"),
            NgayBatDau = boDoc.IsDBNull(s) ? null : boDoc.GetDateTime(s),
            NgayKetThuc = boDoc.IsDBNull(e) ? null : boDoc.GetDateTime(e),
            DaDong = boDoc.GetBoolean("is_closed"),
            LucTao = boDoc.GetDateTime("created_at")
        };
    }
}