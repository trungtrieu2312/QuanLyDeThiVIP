using MySql.Data.MySqlClient;
using QuanLyDeThiAPI.Models;

namespace QuanLyDeThiAPI.Repositories;

public class NhatKyHoatDongRepository
{
    private readonly TroGiupCSDL _csdl;

    public NhatKyHoatDongRepository(TroGiupCSDL csdl)
    {
        _csdl = csdl;
    }

    public void Them(int? maNguoiDung, string hanhDong, string? loaiDoiTuong, int? maDoiTuong, string? chiTiet, string? ip, string? phien, string? thietBi, int ketQua)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand(
            "INSERT INTO nhat_ky_hoat_dong (user_id, action, entity_type, entity_id, detail, ip_address,ma_phien,thiet_bi,ket_qua) " +
            "VALUES (@user, @action, @type, @entity, @detail, @ip,@phien,@thietBi,@ketQua)", ketNoi);
        lenh.Parameters.AddWithValue("@user", (object?)maNguoiDung ?? DBNull.Value);
        lenh.Parameters.AddWithValue("@action", hanhDong);
        lenh.Parameters.AddWithValue("@type", (object?)loaiDoiTuong ?? DBNull.Value);
        lenh.Parameters.AddWithValue("@entity", (object?)maDoiTuong ?? DBNull.Value);
        lenh.Parameters.AddWithValue("@detail", (object?)chiTiet ?? DBNull.Value);
        lenh.Parameters.AddWithValue("@ip", (object?)ip ?? DBNull.Value);
        lenh.Parameters.AddWithValue("@phien", (object?)phien ?? DBNull.Value);
        lenh.Parameters.AddWithValue("@thietBi", (object?)thietBi ?? DBNull.Value);
        lenh.Parameters.AddWithValue("@ketQua", ketQua);
        lenh.ExecuteNonQuery();
    }

    public bool DaDangXuat(string phien)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand("SELECT 1 FROM nhat_ky_hoat_dong WHERE ma_phien=@phien AND action='Logout' LIMIT 1", ketNoi);
        lenh.Parameters.AddWithValue("@phien", phien);
        return lenh.ExecuteScalar() != null;
    }

    // Danh sách loại hành động đã có, để đổ vào ô lọc
    public List<string> LayHanhDong()
    {
        var danhSach = new List<string>();
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand("SELECT DISTINCT action FROM nhat_ky_hoat_dong ORDER BY action", ketNoi);
        using var boDoc = lenh.ExecuteReader();
        while (boDoc.Read()) danhSach.Add(boDoc.GetString(0));
        return danhSach;
    }

    public KetQuaPhanTrang<NhatKyHoatDong> TimKiem(int? maNguoiDung, string? hanhDong, string? tuKhoa,
        DateTime? tu, DateTime? den, int trang, int kichThuocTrang, bool dangNhap, string? ketQuaLoc)
    {
        trang = Math.Max(trang, 1);
        kichThuocTrang = Math.Clamp(kichThuocTrang, 1, 100);

        const string sqlCoSo = "FROM nhat_ky_hoat_dong l LEFT JOIN nguoi_dung u ON u.id = l.user_id ";

        using var ketNoi = _csdl.TaoKetNoi();

        // Gắn điều kiện lọc vào một câu lệnh; dùng cho cả câu đếm và câu lấy dữ liệu
        string TaoDieuKien(MySqlCommand lenh)
        {
            var dieuKien = "WHERE 1 = 1 ";
            if (dangNhap) dieuKien += "AND l.action IN ('Login','LoginFailed','LoginBlocked','Logout') ";
            if (ketQuaLoc == "dat") dieuKien += "AND l.ket_qua BETWEEN 200 AND 299 ";
            if (ketQuaLoc == "loi") dieuKien += "AND l.ket_qua >= 400 ";
            if (maNguoiDung.HasValue)
            {
                dieuKien += "AND l.user_id = @user ";
                lenh.Parameters.AddWithValue("@user", maNguoiDung.Value);
            }
            if (!string.IsNullOrWhiteSpace(hanhDong))
            {
                dieuKien += "AND l.action = @action ";
                lenh.Parameters.AddWithValue("@action", hanhDong);
            }
            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                dieuKien += "AND (l.detail LIKE @kw OR u.full_name LIKE @kw OR u.email LIKE @kw OR l.ma_phien LIKE @kw OR l.ip_address LIKE @kw) ";
                lenh.Parameters.AddWithValue("@kw", "%" + tuKhoa.Trim() + "%");
            }
            if (tu.HasValue)
            {
                dieuKien += "AND l.created_at >= @from ";
                lenh.Parameters.AddWithValue("@from", tu.Value.Date);
            }
            if (den.HasValue)
            {
                dieuKien += "AND l.created_at < @toEnd ";   // gồm cả ngày "to"
                lenh.Parameters.AddWithValue("@toEnd", den.Value.Date.AddDays(1));
            }
            return dieuKien;
        }

        var ketQua = new KetQuaPhanTrang<NhatKyHoatDong> { Trang = trang, KichThuocTrang = kichThuocTrang };

        using (var lenh = new MySqlCommand { Connection = ketNoi })
        {
            lenh.CommandText = "SELECT COUNT(*) " + sqlCoSo + TaoDieuKien(lenh);
            ketQua.Tong = Convert.ToInt32(lenh.ExecuteScalar());
        }

        using (var lenh = new MySqlCommand { Connection = ketNoi })
        {
            lenh.CommandText =
                "SELECT l.id, l.user_id, u.full_name, l.action, l.entity_type, l.entity_id, " +
                "l.detail, l.ip_address, l.ma_phien,l.thiet_bi,l.ket_qua,l.created_at " + sqlCoSo + TaoDieuKien(lenh) +
                $"ORDER BY l.id DESC LIMIT {kichThuocTrang} OFFSET {(trang - 1) * kichThuocTrang}";

            using var boDoc = lenh.ExecuteReader();
            while (boDoc.Read())
            {
                int nguoiDung = boDoc.GetOrdinal("user_id");
                int ten = boDoc.GetOrdinal("full_name");
                int loai = boDoc.GetOrdinal("entity_type");
                int doiTuong = boDoc.GetOrdinal("entity_id");
                int chiTiet = boDoc.GetOrdinal("detail");
                int ip = boDoc.GetOrdinal("ip_address");

                ketQua.DanhSach.Add(new NhatKyHoatDong
                {
                    MaPhien = boDoc["ma_phien"] as string,
                    ThietBi = boDoc["thiet_bi"] as string,
                    KetQua = boDoc["ket_qua"] is DBNull ? null : boDoc.GetInt32("ket_qua"),
                    Id = boDoc.GetInt64("id"),
                    MaNguoiDung = boDoc.IsDBNull(nguoiDung) ? null : boDoc.GetInt32(nguoiDung),
                    TenNguoiDung = boDoc.IsDBNull(ten) ? null : boDoc.GetString(ten),
                    HanhDong = boDoc.GetString("action"),
                    LoaiDoiTuong = boDoc.IsDBNull(loai) ? null : boDoc.GetString(loai),
                    MaDoiTuong = boDoc.IsDBNull(doiTuong) ? null : boDoc.GetInt32(doiTuong),
                    ChiTiet = boDoc.IsDBNull(chiTiet) ? null : boDoc.GetString(chiTiet),
                    DiaChiIp = boDoc.IsDBNull(ip) ? null : boDoc.GetString(ip),
                    LucTao = boDoc.GetDateTime("created_at")
                });
            }
        }

        return ketQua;
    }
}