using MySql.Data.MySqlClient;

namespace QuanLyDeThiVIP.DAL;

public class KhoaRepository(TroGiupCSDL csdl)
{
    public List<Khoa> LayTatCa()
    {
        using var ketNoi = csdl.TaoKetNoi();
        using var lenh = new MySqlCommand("""
            SELECT k.id,k.code,k.name,k.is_active,
              (SELECT COUNT(*) FROM bo_mon b WHERE b.khoa_id=k.id),
              (SELECT COUNT(*) FROM nguoi_dung u JOIN bo_mon b ON b.id=u.department_id
               JOIN vai_tro v ON v.id=u.role_id WHERE b.khoa_id=k.id AND v.name='GiaoVien'),
              (SELECT COUNT(*) FROM de_thi e JOIN mon_hoc m ON e.subject_id=m.id
               JOIN bo_mon b ON m.department_id=b.id WHERE b.khoa_id=k.id)
            FROM khoa k ORDER BY k.name
            """, ketNoi);
        using var doc = lenh.ExecuteReader();
        var ketQua = new List<Khoa>();
        while (doc.Read())
            ketQua.Add(new(doc.GetInt32(0), doc.GetString(1), doc.GetString(2), doc.GetBoolean(3),
                doc.GetInt32(4), doc.GetInt32(5), doc.GetInt32(6)));
        return ketQua;
    }

    public bool Luu(int? id, string ma, string ten)
    {
        using var ketNoi = csdl.TaoKetNoi();
        using var lenh = new MySqlCommand(id == null
            ? "INSERT INTO khoa(code,name) VALUES(@ma,@ten)"
            : "UPDATE khoa SET code=@ma,name=@ten WHERE id=@id", ketNoi);
        lenh.Parameters.AddWithValue("@id", id);
        lenh.Parameters.AddWithValue("@ma", ma);
        lenh.Parameters.AddWithValue("@ten", ten);
        try { return lenh.ExecuteNonQuery() == 1; }
        catch (MySqlException loi) when (loi.Number == 1062)
        {
            throw new LoiNghiepVu("Mã khoa đã tồn tại", 409);
        }
    }

    public bool DatHoatDong(int id, bool bat)
    {
        using var ketNoi = csdl.TaoKetNoi();
        using var lenh = new MySqlCommand("""
            UPDATE khoa SET is_active=@bat WHERE id=@id AND
             (@bat OR NOT EXISTS(SELECT 1 FROM bo_mon WHERE khoa_id=@id AND is_active=1))
            """, ketNoi);
        lenh.Parameters.AddWithValue("@id", id);
        lenh.Parameters.AddWithValue("@bat", bat);
        return lenh.ExecuteNonQuery() == 1;
    }
}
