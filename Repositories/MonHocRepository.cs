using MySql.Data.MySqlClient;
using QuanLyDeThiAPI.Models;

namespace QuanLyDeThiAPI.Repositories;

public class MonHocRepository
{
    private readonly TroGiupCSDL _csdl;

    public MonHocRepository(TroGiupCSDL csdl)
    {
        _csdl = csdl;
    }

    private const string LenhTruyVan =
        "SELECT s.id, s.code, s.name, s.department_id, s.is_active, s.created_at, " +
        "d.name AS department_name " +
        "FROM mon_hoc s JOIN bo_mon d ON d.id = s.department_id ";

    public List<MonHoc> LayTatCa(int? maBoMon, bool chiHoatDong, string? tuKhoa)
    {
        var danhSach = new List<MonHoc>();
        var sql = LenhTruyVan + "WHERE 1 = 1 ";

        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand { Connection = ketNoi };

        if (maBoMon.HasValue)
        {
            sql += "AND s.department_id = @dep ";
            lenh.Parameters.AddWithValue("@dep", maBoMon.Value);
        }
        if (chiHoatDong) sql += "AND s.is_active = 1 ";
        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            sql += "AND (s.code LIKE @kw OR s.name LIKE @kw) ";
            lenh.Parameters.AddWithValue("@kw", "%" + tuKhoa.Trim() + "%");
        }

        lenh.CommandText = sql + "ORDER BY s.code";
        using var boDoc = lenh.ExecuteReader();
        while (boDoc.Read()) danhSach.Add(DocDuLieu(boDoc));
        return danhSach;
    }

    public MonHoc? LayTheoId(int id)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand(LenhTruyVan + "WHERE s.id = @id", ketNoi);
        lenh.Parameters.AddWithValue("@id", id);
        using var boDoc = lenh.ExecuteReader();
        return boDoc.Read() ? DocDuLieu(boDoc) : null;
    }

    public bool MaDaTonTai(string ma, int? maLoaiTru = null)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand(
            "SELECT COUNT(*) FROM mon_hoc WHERE code = @code AND (@ex IS NULL OR id <> @ex)", ketNoi);
        lenh.Parameters.AddWithValue("@code", ma);
        lenh.Parameters.AddWithValue("@ex", (object?)maLoaiTru ?? DBNull.Value);
        return Convert.ToInt32(lenh.ExecuteScalar()) > 0;
    }

    public int Them(string ma, string ten, int maBoMon)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand(
            "INSERT INTO mon_hoc (code, name, department_id) VALUES (@code, @name, @dep); " +
            "SELECT LAST_INSERT_ID();", ketNoi);
        lenh.Parameters.AddWithValue("@code", ma);
        lenh.Parameters.AddWithValue("@name", ten);
        lenh.Parameters.AddWithValue("@dep", maBoMon);
        return Convert.ToInt32(lenh.ExecuteScalar());
    }

    public void CapNhat(int id, string ma, string ten, int maBoMon)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand(
            "UPDATE mon_hoc SET code = @code, name = @name, department_id = @dep WHERE id = @id", ketNoi);
        lenh.Parameters.AddWithValue("@code", ma);
        lenh.Parameters.AddWithValue("@name", ten);
        lenh.Parameters.AddWithValue("@dep", maBoMon);
        lenh.Parameters.AddWithValue("@id", id);
        lenh.ExecuteNonQuery();
    }

    public void DatHoatDong(int id, bool dangHoatDong)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand("UPDATE mon_hoc SET is_active = @a WHERE id = @id", ketNoi);
        lenh.Parameters.AddWithValue("@a", dangHoatDong);
        lenh.Parameters.AddWithValue("@id", id);
        lenh.ExecuteNonQuery();
    }

    private static MonHoc DocDuLieu(MySqlDataReader boDoc) => new()
    {
        Id = boDoc.GetInt32("id"),
        Ma = boDoc.GetString("code"),
        Ten = boDoc.GetString("name"),
        MaBoMon = boDoc.GetInt32("department_id"),
        TenBoMon = boDoc.GetString("department_name"),
        DangHoatDong = boDoc.GetBoolean("is_active"),
        LucTao = boDoc.GetDateTime("created_at")
    };
}