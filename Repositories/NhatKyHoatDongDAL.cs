using MySql.Data.MySqlClient;
using QuanLyDeThiAPI.Models;

namespace QuanLyDeThiAPI.Repositories;

public class NhatKyHoatDongDAL
{
    private readonly TroGiupCSDL _csdl;

    public NhatKyHoatDongDAL(TroGiupCSDL csdl)
    {
        _csdl = csdl;
    }

    public void Them(int? maNguoiDung, string hanhDong, string? loaiDoiTuong, int? maDoiTuong, string? chiTiet, string? ip)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand(
            "INSERT INTO nhat_ky_hoat_dong (user_id, action, entity_type, entity_id, detail, ip_address) " +
            "VALUES (@user, @action, @type, @entity, @detail, @ip)", ketNoi);
        lenh.Parameters.AddWithValue("@user", (object?)maNguoiDung ?? DBNull.Value);
        lenh.Parameters.AddWithValue("@action", hanhDong);
        lenh.Parameters.AddWithValue("@type", (object?)loaiDoiTuong ?? DBNull.Value);
        lenh.Parameters.AddWithValue("@entity", (object?)maDoiTuong ?? DBNull.Value);
        lenh.Parameters.AddWithValue("@detail", (object?)chiTiet ?? DBNull.Value);
        lenh.Parameters.AddWithValue("@ip", (object?)ip ?? DBNull.Value);
        lenh.ExecuteNonQuery();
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
        DateTime? tu, DateTime? den, int trang, int kichThuocTrang)
    {
        trang = Math.Max(trang, 1);
        kichThuocTrang = Math.Clamp(kichThuocTrang, 1, 100);

        const string sqlCoSo = "FROM nhat_ky_hoat_dong l LEFT JOIN nguoi_dung u ON u.id = l.user_id ";

        using var ketNoi = _csdl.TaoKetNoi();

        // Gắn điều kiện lọc vào một câu lệnh; dùng cho cả câu đếm và câu lấy dữ liệu
        string TaoDieuKien(MySqlCommand lenh)
        {
            var dieuKien = "WHERE 1 = 1 ";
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
                dieuKien += "AND (l.detail LIKE @kw OR u.full_name LIKE @kw OR u.email LIKE @kw) ";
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
                "l.detail, l.ip_address, l.created_at " + sqlCoSo + TaoDieuKien(lenh) +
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