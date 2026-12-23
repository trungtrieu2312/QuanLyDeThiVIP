using MySql.Data.MySqlClient;
using QuanLyDeThiAPI.Models;

namespace QuanLyDeThiAPI.Repositories;

public class NguoiDungRepository
{
    private readonly TroGiupCSDL _csdl;

    public NguoiDungRepository(TroGiupCSDL csdl)
    {
        _csdl = csdl;
    }

    private const string LenhTruyVan =
        "SELECT u.id, u.full_name, u.email, u.password_hash, u.role_id, u.department_id, " +
        "u.is_locked, u.must_change_password, u.last_login_at, u.created_at, u.updated_at, " +
        "r.name AS role_name " +
        "FROM nguoi_dung u JOIN vai_tro r ON r.id = u.role_id ";

    public NguoiDung? LayTheoEmail(string email)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand(LenhTruyVan + "WHERE u.email = @email", ketNoi);
        lenh.Parameters.AddWithValue("@email", email);   // tham số: chống SQL Injection
        using var boDoc = lenh.ExecuteReader();
        return boDoc.Read() ? DocDuLieu(boDoc) : null;
    }

    public NguoiDung? LayTheoId(int id)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand(LenhTruyVan + "WHERE u.id = @id", ketNoi);
        lenh.Parameters.AddWithValue("@id", id);
        using var boDoc = lenh.ExecuteReader();
        return boDoc.Read() ? DocDuLieu(boDoc) : null;
    }

    public int Dem()
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand("SELECT COUNT(*) FROM nguoi_dung", ketNoi);
        return Convert.ToInt32(lenh.ExecuteScalar());
    }

    public void CapNhatLanDangNhapCuoi(int id)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand("UPDATE nguoi_dung SET last_login_at = NOW() WHERE id = @id", ketNoi);
        lenh.Parameters.AddWithValue("@id", id);
        lenh.ExecuteNonQuery();
    }

    // Thêm người dùng, trả về id vừa tạo. Truyền tên vai trò (Admin, GiaoVien...) thay vì role_id.
    public int Them(string hoTen, string email, string maBamMatKhau, string tenVaiTro, int? maBoMon)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand(
            "INSERT INTO nguoi_dung (full_name, email, password_hash, role_id, department_id) " +
            "VALUES (@fullName, @email, @hash, (SELECT id FROM vai_tro WHERE name = @role), @dep); " +
            "SELECT LAST_INSERT_ID();", ketNoi);
        lenh.Parameters.AddWithValue("@fullName", hoTen);
        lenh.Parameters.AddWithValue("@email", email);
        lenh.Parameters.AddWithValue("@hash", maBamMatKhau);
        lenh.Parameters.AddWithValue("@role", tenVaiTro);
        lenh.Parameters.AddWithValue("@dep", (object?)maBoMon ?? DBNull.Value);
        return Convert.ToInt32(lenh.ExecuteScalar());
    }

    private static NguoiDung DocDuLieu(MySqlDataReader boDoc)
    {
        int boMonHienTai = boDoc.GetOrdinal("department_id");
        int cuoi = boDoc.GetOrdinal("last_login_at");

        return new NguoiDung
        {
            Id = boDoc.GetInt32("id"),
            HoTen = boDoc.GetString("full_name"),
            Email = boDoc.GetString("email"),
            MaBamMatKhau = boDoc.GetString("password_hash"),
            MaVaiTro = boDoc.GetInt32("role_id"),
            MaBoMon = boDoc.IsDBNull(boMonHienTai) ? null : boDoc.GetInt32(boMonHienTai),
            DaKhoa = boDoc.GetBoolean("is_locked"),
            PhaiDoiMatKhau = boDoc.GetBoolean("must_change_password"),
            LanDangNhapCuoi = boDoc.IsDBNull(cuoi) ? null : boDoc.GetDateTime(cuoi),
            LucTao = boDoc.GetDateTime("created_at"),
            LucCapNhat = boDoc.GetDateTime("updated_at"),
            TenVaiTro = boDoc.GetString("role_name")
        };
    }


    // Tìm kiếm + lọc. Tham số nào null thì bỏ qua điều kiện đó.
    public List<NguoiDung> TimKiem(string? tuKhoa, string? vaiTro, int? maBoMon)
    {
        var danhSach = new List<NguoiDung>();
        var sql = LenhTruyVan + "WHERE 1 = 1 ";

        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand { Connection = ketNoi };

        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            sql += "AND (u.full_name LIKE @kw OR u.email LIKE @kw) ";
            lenh.Parameters.AddWithValue("@kw", "%" + tuKhoa.Trim() + "%");
        }
        if (!string.IsNullOrWhiteSpace(vaiTro))
        {
            sql += "AND r.name = @role ";
            lenh.Parameters.AddWithValue("@role", vaiTro);
        }
        if (maBoMon.HasValue)
        {
            sql += "AND u.department_id = @dep ";
            lenh.Parameters.AddWithValue("@dep", maBoMon.Value);
        }

        lenh.CommandText = sql + "ORDER BY u.id";
        using var boDoc = lenh.ExecuteReader();
        while (boDoc.Read()) danhSach.Add(DocDuLieu(boDoc));
        return danhSach;
    }

    public bool EmailDaTonTai(string email)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand("SELECT COUNT(*) FROM nguoi_dung WHERE email = @email", ketNoi);
        lenh.Parameters.AddWithValue("@email", email);
        return Convert.ToInt32(lenh.ExecuteScalar()) > 0;
    }

    public List<VaiTro> LayDanhSachVaiTro()
    {
        var danhSach = new List<VaiTro>();
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand("SELECT id, name, description FROM vai_tro ORDER BY id", ketNoi);
        using var boDoc = lenh.ExecuteReader();
        while (boDoc.Read())
        {
            int moTa = boDoc.GetOrdinal("description");
            danhSach.Add(new VaiTro
            {
                Id = boDoc.GetInt32("id"),
                Ten = boDoc.GetString("name"),
                MoTa = boDoc.IsDBNull(moTa) ? null : boDoc.GetString(moTa)
            });
        }
        return danhSach;
    }

    public void Sua(int id, string hoTen, string tenVaiTro, int? maBoMon)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand(
            "UPDATE nguoi_dung SET full_name = @name, " +
            "role_id = (SELECT id FROM vai_tro WHERE name = @role), " +
            "department_id = @dep WHERE id = @id", ketNoi);
        lenh.Parameters.AddWithValue("@name", hoTen);
        lenh.Parameters.AddWithValue("@role", tenVaiTro);
        lenh.Parameters.AddWithValue("@dep", (object?)maBoMon ?? DBNull.Value);
        lenh.Parameters.AddWithValue("@id", id);
        lenh.ExecuteNonQuery();
    }

    public void DatTrangThaiKhoa(int id, bool daKhoa)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand("UPDATE nguoi_dung SET is_locked = @l WHERE id = @id", ketNoi);
        lenh.Parameters.AddWithValue("@l", daKhoa);
        lenh.Parameters.AddWithValue("@id", id);
        lenh.ExecuteNonQuery();
    }

    public void DatMatKhau(int id, string maBamMatKhau, bool phaiDoi)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand(
            "UPDATE nguoi_dung SET password_hash = @h, must_change_password = @m WHERE id = @id", ketNoi);
        lenh.Parameters.AddWithValue("@h", maBamMatKhau);
        lenh.Parameters.AddWithValue("@m", phaiDoi);
        lenh.Parameters.AddWithValue("@id", id);
        lenh.ExecuteNonQuery();
    }
}