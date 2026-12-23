using MySql.Data.MySqlClient;
using QuanLyDeThiAPI.Models;

namespace QuanLyDeThiAPI.Repositories;

public class ThongKeRepository
{
    private readonly TroGiupCSDL _csdl;

    public ThongKeRepository(TroGiupCSDL csdl)
    {
        _csdl = csdl;
    }

    public DuLieuThongKe LayThongKe()
    {
        using var ketNoi = _csdl.TaoKetNoi();

        // Bảo đảm trạng thái nào cũng có mặt (kể cả khi chưa có đề nào), theo đúng thứ tự quy trình
        var theoTrangThai = DocCapGiaTri(ketNoi, "SELECT status, COUNT(*) FROM de_thi WHERE deleted_at IS NULL GROUP BY status")
            .ToDictionary(x => x.Ten, x => x.SoLuong);
        var thuTuTrangThai = new[]
        {
            TrangThaiDeThi.Nhap, TrangThaiDeThi.ChoDuyet, TrangThaiDeThi.CanSua,
            TrangThaiDeThi.DaDuyet, TrangThaiDeThi.SanSangIn, TrangThaiDeThi.DaIn
        };

        return new DuLieuThongKe
        {
            TongNguoiDung = LayGiaTri(ketNoi, "SELECT COUNT(*) FROM nguoi_dung"),
            SoNguoiBiKhoa = LayGiaTri(ketNoi, "SELECT COUNT(*) FROM nguoi_dung WHERE is_locked = 1"),
            TongBoMon = LayGiaTri(ketNoi, "SELECT COUNT(*) FROM bo_mon"),
            TongMonHoc = LayGiaTri(ketNoi, "SELECT COUNT(*) FROM mon_hoc"),
            TongDotThi = LayGiaTri(ketNoi, "SELECT COUNT(*) FROM dot_thi"),
            TongDeThi = LayGiaTri(ketNoi, "SELECT COUNT(*) FROM de_thi WHERE deleted_at IS NULL"),
            SoLanIn = LayGiaTri(ketNoi, "SELECT COUNT(*) FROM nhat_ky_in"),
            TongSoBanIn = LayGiaTri(ketNoi, "SELECT COALESCE(SUM(copies), 0) FROM nhat_ky_in"),

            DeTheoTrangThai = thuTuTrangThai.Select(s => new MucDem(s, theoTrangThai.GetValueOrDefault(s))).ToList(),

            DeTheoBoMon = DocCapGiaTri(ketNoi,
                "SELECT d.name, COUNT(e.id) " +
                "FROM bo_mon d " +
                "LEFT JOIN mon_hoc s ON s.department_id = d.id " +
                "LEFT JOIN de_thi e ON e.deleted_at IS NULL AND e.subject_id = s.id " +
                "GROUP BY d.id, d.name ORDER BY d.name"),

            DeTheoMonHoc = DocCapGiaTri(ketNoi,
                "SELECT s.name, COUNT(e.id) AS c " +
                "FROM mon_hoc s JOIN de_thi e ON e.deleted_at IS NULL AND e.subject_id = s.id " +
                "GROUP BY s.id, s.name ORDER BY c DESC, s.name LIMIT 10"),

            DeTheoGiaoVien = DocCapGiaTri(ketNoi,
                "SELECT u.full_name, COUNT(e.id) AS c " +
                "FROM nguoi_dung u JOIN de_thi e ON e.deleted_at IS NULL AND e.created_by = u.id " +
                "GROUP BY u.id, u.full_name ORDER BY c DESC, u.full_name LIMIT 10"),

            NguoiDungTheoVaiTro = DocCapGiaTri(ketNoi,
                "SELECT r.name, COUNT(u.id) " +
                "FROM vai_tro r LEFT JOIN nguoi_dung u ON u.role_id = r.id " +
                "GROUP BY r.id, r.name ORDER BY r.id")
        };
    }

    private static int LayGiaTri(MySqlConnection ketNoi, string sql)
    {
        using var lenh = new MySqlCommand(sql, ketNoi);
        return Convert.ToInt32(lenh.ExecuteScalar());
    }

    // Đọc kết quả dạng (tên, số lượng)
    private static List<MucDem> DocCapGiaTri(MySqlConnection ketNoi, string sql)
    {
        var danhSach = new List<MucDem>();
        using var lenh = new MySqlCommand(sql, ketNoi);
        using var boDoc = lenh.ExecuteReader();
        while (boDoc.Read())
            danhSach.Add(new MucDem(boDoc.GetString(0), Convert.ToInt32(boDoc.GetValue(1))));
        return danhSach;
    }
}