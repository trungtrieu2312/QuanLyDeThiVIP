using MySql.Data.MySqlClient;
using QuanLyDeThiAPI.Models;

namespace QuanLyDeThiAPI.Repositories;

public class BoMonRepository
{
    private readonly TroGiupCSDL _csdl;

    public BoMonRepository(TroGiupCSDL csdl)
    {
        _csdl = csdl;
    }

    private const string LenhTruyVan =
        "SELECT d.khoa_id,k.name AS ten_khoa,d.id, d.code, d.name, d.head_user_id, d.is_active, d.created_at, " +
        "u.full_name AS head_user_name " +
        "FROM bo_mon d JOIN khoa k ON k.id=d.khoa_id LEFT JOIN nguoi_dung u ON u.id = d.head_user_id ";

    public List<BoMon> LayTatCa(bool chiHoatDong = false)
    {
        var danhSach = new List<BoMon>();
        using var ketNoi = _csdl.TaoKetNoi();
        var sql = LenhTruyVan + (chiHoatDong ? "WHERE d.is_active = 1 " : "") + "ORDER BY d.name";
        using var lenh = new MySqlCommand(sql, ketNoi);
        using var boDoc = lenh.ExecuteReader();
        while (boDoc.Read()) danhSach.Add(DocDuLieu(boDoc));
        return danhSach;
    }

    public BoMon? LayTheoId(int id)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand(LenhTruyVan + "WHERE d.id = @id", ketNoi);
        lenh.Parameters.AddWithValue("@id", id);
        using var boDoc = lenh.ExecuteReader();
        return boDoc.Read() ? DocDuLieu(boDoc) : null;
    }

    public bool TonTai(int id)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand("SELECT COUNT(*) FROM bo_mon WHERE id = @id", ketNoi);
        lenh.Parameters.AddWithValue("@id", id);
        return Convert.ToInt32(lenh.ExecuteScalar()) > 0;
    }

    // excludeId: khi sửa, bỏ qua chính bản ghi đang sửa
    public bool MaDaTonTai(string ma, int? maLoaiTru = null)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand(
            "SELECT COUNT(*) FROM bo_mon WHERE code = @code AND (@ex IS NULL OR id <> @ex)", ketNoi);
        lenh.Parameters.AddWithValue("@code", ma);
        lenh.Parameters.AddWithValue("@ex", (object?)maLoaiTru ?? DBNull.Value);
        return Convert.ToInt32(lenh.ExecuteScalar()) > 0;
    }

    public bool CoMonDangHoatDong(int id)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand(
            "SELECT COUNT(*) FROM mon_hoc WHERE department_id = @id AND is_active = 1", ketNoi);
        lenh.Parameters.AddWithValue("@id", id);
        return Convert.ToInt32(lenh.ExecuteScalar()) > 0;
    }

    public int Them(string ma, string ten, int maKhoa)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand(
            "INSERT INTO bo_mon (code, name,khoa_id) VALUES (@code, @name,@khoa); SELECT LAST_INSERT_ID();", ketNoi);
        lenh.Parameters.AddWithValue("@code", ma);
        lenh.Parameters.AddWithValue("@name", ten);
        lenh.Parameters.AddWithValue("@khoa", maKhoa);
        return Convert.ToInt32(lenh.ExecuteScalar());
    }

    public void Sua(int id, string ma, string ten, int maKhoa)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand(
            "UPDATE bo_mon SET khoa_id=@khoa, code = @code, name = @name WHERE id = @id", ketNoi);
        lenh.Parameters.AddWithValue("@code", ma);
        lenh.Parameters.AddWithValue("@name", ten);
        lenh.Parameters.AddWithValue("@khoa", maKhoa);
        lenh.Parameters.AddWithValue("@id", id);
        lenh.ExecuteNonQuery();
    }

    public void DatHoatDong(int id, bool dangHoatDong)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand("UPDATE bo_mon SET is_active = @a WHERE id = @id", ketNoi);
        lenh.Parameters.AddWithValue("@a", dangHoatDong);
        lenh.Parameters.AddWithValue("@id", id);
        lenh.ExecuteNonQuery();
    }

    // userId = null nghĩa là bỏ gán Trưởng bộ môn
    public void DatTruongBoMon(int maBoMon, int? maNguoiDung)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand(
            "UPDATE bo_mon SET head_user_id = @u WHERE id = @d", ketNoi);
        lenh.Parameters.AddWithValue("@u", (object?)maNguoiDung ?? DBNull.Value);
        lenh.Parameters.AddWithValue("@d", maBoMon);
        lenh.ExecuteNonQuery();
    }

    private static BoMon DocDuLieu(MySqlDataReader boDoc)
    {
        int truongBoMon = boDoc.GetOrdinal("head_user_id");
        int tenTruongBoMon = boDoc.GetOrdinal("head_user_name");

        return new BoMon
        {
            Id = boDoc.GetInt32("id"),
            MaKhoa = boDoc.GetInt32("khoa_id"),
            TenKhoa = boDoc.GetString("ten_khoa"),
            Ma = boDoc.GetString("code"),
            Ten = boDoc.GetString("name"),
            MaTruongBoMon = boDoc.IsDBNull(truongBoMon) ? null : boDoc.GetInt32(truongBoMon),
            TenTruongBoMon = boDoc.IsDBNull(tenTruongBoMon) ? null : boDoc.GetString(tenTruongBoMon),
            DangHoatDong = boDoc.GetBoolean("is_active"),
            LucTao = boDoc.GetDateTime("created_at")
        };
    }
}