using MySql.Data.MySqlClient;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Services;

namespace QuanLyDeThiAPI.Repositories;

public partial class DeThiRepository
{
    private readonly TroGiupCSDL _csdl;

    public DeThiRepository(TroGiupCSDL csdl)
    {
        _csdl = csdl;
    }

    private const string LenhTruyVan =
        "SELECT e.id, e.code, e.title, e.subject_id, e.exam_period_id, e.created_by, e.exam_type, " +
        "e.duration_minutes, e.total_score, e.notes, e.status, e.submitted_at, e.approved_at, " +
        "e.created_at, COALESCE(e.deleted_at,e.updated_at) AS updated_at, e.phien_ban,e.ban_pdf,e.ban_duyet,p.academic_year,p.semester, " +
        "b.name AS ten_bm,k.name AS ten_khoa,k.id AS khoa_id, " +
        "s.code AS subject_code, s.name AS subject_name, b.id AS department_id, " +
        "p.name AS period_name, u.full_name AS creator_name, " +
        "(SELECT COUNT(*) FROM cau_hoi q WHERE q.exam_id = e.id) AS question_count " +
        "FROM de_thi e " +
        "JOIN mon_hoc s ON s.id = e.subject_id " +
        "JOIN bo_mon b ON b.id=COALESCE(e.bo_mon_goc,s.department_id) JOIN khoa k ON k.id=b.khoa_id " +
        "LEFT JOIN dot_thi p ON p.id = e.exam_period_id " +
        "JOIN nguoi_dung u ON u.id = e.created_by ";

    // ---------- ĐỌC ----------

    // Tham số nào null thì bỏ qua điều kiện đó
    public List<DeThi> TimKiem(int? nguoiTao, string? tuKhoa, int? maMonHoc, int? maDot, string? trangThai,
        int? maBoMon = null, bool boQuaNhap = false, string? namHoc = null, int? hocKy = null, int? maKhoa = null, bool thungRac = false)
    {
        var danhSach = new List<DeThi>();
        if (thungRac && !nguoiTao.HasValue) throw new ArgumentException("Thùng rác cần mã người tạo.");
        var sql = LenhTruyVan + (thungRac
            ? "WHERE e.deleted_at IS NOT NULL AND e.status = 'Draft' "
            : "WHERE e.deleted_at IS NULL ");

        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand { Connection = ketNoi };

        if (nguoiTao.HasValue)
        {
            sql += "AND e.created_by = @creator ";
            lenh.Parameters.AddWithValue("@creator", nguoiTao.Value);
        }
        if (maBoMon.HasValue)
        {
            sql += "AND b.id = @dep ";
            lenh.Parameters.AddWithValue("@dep", maBoMon.Value);
        }
        if (boQuaNhap)
        {
            sql += "AND e.status <> 'Draft' ";
        }
        if (namHoc != null)
        {
            sql += "AND p.academic_year=@nam ";
            lenh.Parameters.AddWithValue("@nam", namHoc);
        }
        if (hocKy != null)
        {
            sql += "AND p.semester=@ky ";
            lenh.Parameters.AddWithValue("@ky", hocKy);
        }
        if (maKhoa != null)
        {
            sql += "AND b.khoa_id=@khoa ";
            lenh.Parameters.AddWithValue("@khoa", maKhoa);
        }
        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            sql += "AND (e.title LIKE @kw OR e.code LIKE @kw OR s.name LIKE @kw) ";
            lenh.Parameters.AddWithValue("@kw", "%" + tuKhoa.Trim() + "%");
        }
        if (maMonHoc.HasValue)
        {
            sql += "AND e.subject_id = @subject ";
            lenh.Parameters.AddWithValue("@subject", maMonHoc.Value);
        }
        if (maDot.HasValue)
        {
            sql += "AND e.exam_period_id = @period ";
            lenh.Parameters.AddWithValue("@period", maDot.Value);
        }
        if (!string.IsNullOrWhiteSpace(trangThai))
        {
            sql += "AND e.status = @status ";
            lenh.Parameters.AddWithValue("@status", trangThai);
        }

        lenh.CommandText = sql + "ORDER BY e.updated_at DESC, e.id DESC";
        using var boDoc = lenh.ExecuteReader();
        while (boDoc.Read()) danhSach.Add(DocDuLieu(boDoc));
        return danhSach;
    }

    // Cùng khóa và phiên bản với thao tác sửa, gửi duyệt để tránh ghi đè giữa các tab.
    public bool ChuyenDeNhap(int id, int nguoiTao, int phienBan, bool khoiPhuc)
    {
        using var db = _csdl.TaoKetNoi();
        using var tx = db.BeginTransaction();
        var kho = new KhoLamViec(db, tx);
        int soDong = kho.Ghi("""
            UPDATE de_thi SET deleted_at = IF(@p3, NULL, NOW()), phien_ban = phien_ban + 1
            WHERE id = @p0 AND created_by = @p1 AND phien_ban = @p2
              AND status = 'Draft' AND (deleted_at IS NOT NULL) = @p3
            """, id, nguoiTao, phienBan, khoiPhuc ? 1 : 0);
        if (soDong != 1) return false;

        // Tăng lần lưu để chặn tab cũ. Chỉ cập nhật phiên bản nháp khớp với đề ngay trước khi xóa.
        kho.Ghi("""
            UPDATE ban_nhap_de_thi SET lan = lan + 1,
              du_lieu = CASE
                WHEN @p2 = 1 AND JSON_VALID(du_lieu) THEN
                  IF(JSON_EXTRACT(du_lieu, '$.phienBan') = @p3,
                     JSON_SET(du_lieu, '$.phienBan', @p4), du_lieu)
                ELSE du_lieu END
            WHERE nguoi = @p0 AND de_id = @p1
            """, nguoiTao, id, khoiPhuc ? 1 : 0, phienBan - 1, phienBan + 1);
        ThemLichSuDe(db, tx, id, HanhDongDeThi.CapNhat, TrangThaiDeThi.Nhap, TrangThaiDeThi.Nhap,
            nguoiTao, khoiPhuc ? "Khôi phục đề từ Thùng rác" : "Chuyển đề vào Thùng rác");
        tx.Commit();
        return true;
    }

    public DeThi? LayTheoId(int id, bool kemCauHoi = false)
    {
        using var ketNoi = _csdl.TaoKetNoi();

        // Đọc đề, câu hỏi và đáp án từ cùng một phiên bản dữ liệu.
        using var giaoDich = ketNoi.BeginTransaction(System.Data.IsolationLevel.RepeatableRead);
        var ketQua = DocDeThi(ketNoi, giaoDich, id, kemCauHoi);
        giaoDich.Commit();
        return ketQua;
    }

    private static DeThi? DocDeThi(MySqlConnection ketNoi, MySqlTransaction giaoDich, int id, bool kemCauHoi)
    {
        DeThi? deThi;
        using (var lenh = new MySqlCommand(LenhTruyVan + "WHERE e.id = @id AND e.deleted_at IS NULL", ketNoi, giaoDich))
        {
            lenh.Parameters.AddWithValue("@id", id);
            using var boDoc = lenh.ExecuteReader();
            deThi = boDoc.Read() ? DocDuLieu(boDoc) : null;
        }   // Bộ đọc phải đóng xong thì mới chạy được câu lệnh tiếp theo trên cùng kết nối

        if (deThi != null && kemCauHoi)
            deThi.CacCauHoi = TaiCauHoi(ketNoi, id, giaoDich);

        return deThi;
    }

    public List<LichSuDeThi> LayLichSu(int maDeThi)
    {
        var danhSach = new List<LichSuDeThi>();
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand(
            "SELECT h.id, h.exam_id, h.action, h.from_status, h.to_status, h.performed_by, h.comment, " +
            "h.phien_ban,h.ban_pdf,h.created_at, u.full_name AS performer_name " +
            "FROM lich_su_de_thi h JOIN nguoi_dung u ON u.id = h.performed_by " +
            "WHERE h.exam_id = @id ORDER BY h.id", ketNoi);
        lenh.Parameters.AddWithValue("@id", maDeThi);
        using var boDoc = lenh.ExecuteReader();
        while (boDoc.Read())
        {
            int tu = boDoc.GetOrdinal("from_status");
            int nhanXet = boDoc.GetOrdinal("comment");
            danhSach.Add(new LichSuDeThi
            {
                PhienBan = boDoc["phien_ban"] is DBNull ? null : boDoc.GetInt32("phien_ban"),
                BanPdf = boDoc["ban_pdf"] is DBNull ? null : boDoc.GetInt32("ban_pdf"),
                Id = boDoc.GetInt64("id"),
                MaDeThi = boDoc.GetInt32("exam_id"),
                HanhDong = boDoc.GetString("action"),
                TrangThaiCu = boDoc.IsDBNull(tu) ? null : boDoc.GetString(tu),
                TrangThaiMoi = boDoc.GetString("to_status"),
                NguoiThucHien = boDoc.GetInt32("performed_by"),
                NhanXet = boDoc.IsDBNull(nhanXet) ? null : boDoc.GetString(nhanXet),
                LucTao = boDoc.GetDateTime("created_at"),
                TenNguoiThucHien = boDoc.GetString("performer_name")
            });
        }
        return danhSach;
    }

    // Lịch sử xử lý toàn hệ thống, có lọc và phân trang
    public KetQuaPhanTrang<BanGhiLichSu> TimLichSu(int? maDeThi, int? maNguoiDung, string? hanhDong, string? trangThai,
        DateTime? tu, DateTime? den, int trang, int kichThuocTrang)
    {
        trang = Math.Max(trang, 1);
        kichThuocTrang = Math.Clamp(kichThuocTrang, 1, 100);

        const string sqlCoSo =
            "FROM lich_su_de_thi h " +
            "JOIN de_thi e ON e.id = h.exam_id " +
            "JOIN nguoi_dung u ON u.id = h.performed_by ";

        using var ketNoi = _csdl.TaoKetNoi();

        string TaoDieuKien(MySqlCommand lenh)
        {
            var dieuKien = "WHERE 1 = 1 ";
            if (maDeThi.HasValue)
            {
                dieuKien += "AND h.exam_id = @exam ";
                lenh.Parameters.AddWithValue("@exam", maDeThi.Value);
            }
            if (maNguoiDung.HasValue)
            {
                dieuKien += "AND h.performed_by = @user ";
                lenh.Parameters.AddWithValue("@user", maNguoiDung.Value);
            }
            if (!string.IsNullOrWhiteSpace(hanhDong))
            {
                dieuKien += "AND h.action = @action ";
                lenh.Parameters.AddWithValue("@action", hanhDong);
            }
            if (!string.IsNullOrWhiteSpace(trangThai))
            {
                dieuKien += "AND h.to_status = @status ";
                lenh.Parameters.AddWithValue("@status", trangThai);
            }
            if (tu.HasValue)
            {
                dieuKien += "AND h.created_at >= @from ";
                lenh.Parameters.AddWithValue("@from", tu.Value.Date);
            }
            if (den.HasValue)
            {
                dieuKien += "AND h.created_at < @toEnd ";
                lenh.Parameters.AddWithValue("@toEnd", den.Value.Date.AddDays(1));
            }
            return dieuKien;
        }

        var ketQua = new KetQuaPhanTrang<BanGhiLichSu> { Trang = trang, KichThuocTrang = kichThuocTrang };

        using (var lenh = new MySqlCommand { Connection = ketNoi })
        {
            lenh.CommandText = "SELECT COUNT(*) " + sqlCoSo + TaoDieuKien(lenh);
            ketQua.Tong = Convert.ToInt32(lenh.ExecuteScalar());
        }

        using (var lenh = new MySqlCommand { Connection = ketNoi })
        {
            lenh.CommandText =
                "SELECT h.id, h.exam_id, e.code, e.title, h.action, h.from_status, h.to_status, " +
                "h.comment, h.phien_ban,h.ban_pdf,h.created_at, u.full_name AS performer_name " + sqlCoSo + TaoDieuKien(lenh) +
                $"ORDER BY h.id DESC LIMIT {kichThuocTrang} OFFSET {(trang - 1) * kichThuocTrang}";

            using var boDoc = lenh.ExecuteReader();
            while (boDoc.Read())
            {
                int tuNgay = boDoc.GetOrdinal("from_status");
                int nhanXet = boDoc.GetOrdinal("comment");
                ketQua.DanhSach.Add(new BanGhiLichSu
                {
                    PhienBan = boDoc["phien_ban"] is DBNull ? null : boDoc.GetInt32("phien_ban"),
                    BanPdf = boDoc["ban_pdf"] is DBNull ? null : boDoc.GetInt32("ban_pdf"),
                    Id = boDoc.GetInt64("id"),
                    MaDeThi = boDoc.GetInt32("exam_id"),
                    MaDe = boDoc.GetString("code"),
                    TieuDeThi = boDoc.GetString("title"),
                    HanhDong = boDoc.GetString("action"),
                    TrangThaiCu = boDoc.IsDBNull(tuNgay) ? null : boDoc.GetString(tuNgay),
                    TrangThaiMoi = boDoc.GetString("to_status"),
                    NhanXet = boDoc.IsDBNull(nhanXet) ? null : boDoc.GetString(nhanXet),
                    TenNguoiThucHien = boDoc.GetString("performer_name"),
                    LucTao = boDoc.GetDateTime("created_at")
                });
            }
        }

        return ketQua;
    }


    // Lịch sử các lần duyệt / yêu cầu chỉnh sửa của một bộ môn, mới nhất trước
    public List<BanGhiDuyet> LayDaXuLyTheoBoMon(int maBoMon)
    {
        var danhSach = new List<BanGhiDuyet>();
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand(
            "SELECT h.id, h.exam_id, e.code, e.title, s.name AS subject_name, " +
            "h.action, h.to_status, h.comment, h.phien_ban,h.ban_pdf,h.created_at, u.full_name AS performer_name " +
            "FROM lich_su_de_thi h " +
            "JOIN de_thi e ON e.id = h.exam_id " +
            "JOIN mon_hoc s ON s.id = e.subject_id " +
            "JOIN nguoi_dung u ON u.id = h.performed_by " +
            "WHERE COALESCE(e.bo_mon_goc,s.department_id) = @dep AND h.action IN ('Approve', 'Reject') " +
            "ORDER BY h.id DESC", ketNoi);
        lenh.Parameters.AddWithValue("@dep", maBoMon);
        using var boDoc = lenh.ExecuteReader();
        while (boDoc.Read())
        {
            int nhanXet = boDoc.GetOrdinal("comment");
            danhSach.Add(new BanGhiDuyet
            {
                Id = boDoc.GetInt64("id"),
                MaDeThi = boDoc.GetInt32("exam_id"),
                MaDe = boDoc.GetString("code"),
                TieuDeThi = boDoc.GetString("title"),
                TenMonHoc = boDoc.GetString("subject_name"),
                HanhDong = boDoc.GetString("action"),
                KetQua = boDoc.GetString("to_status"),
                NhanXet = boDoc.IsDBNull(nhanXet) ? null : boDoc.GetString(nhanXet),
                TenNguoiThucHien = boDoc.GetString("performer_name"),
                LucTao = boDoc.GetDateTime("created_at")
            });
        }
        return danhSach;
    }

    // ---------- GHI (dùng transaction: lưu hết hoặc không lưu gì) ----------

    public DeThi Them(DeThi deThi, List<CauHoi> danhSachCauHoi, BanPdf? tep = null)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var giaoDich = ketNoi.BeginTransaction();   // không Commit thì tự Rollback khi ra khỏi hàm

        int id;
        using (var lenh = new MySqlCommand(
            "INSERT INTO de_thi (code, title, subject_id, exam_period_id, created_by, exam_type, " +
            "duration_minutes, total_score, notes, status, ban_pdf, bo_mon_goc) " +
            "VALUES (@code, @title, @subject, @period, @creator, @type, @duration, @score, @notes, @status, @ban,(SELECT department_id FROM mon_hoc WHERE id=@subject)); " +
            "SELECT LAST_INSERT_ID();", ketNoi, giaoDich))
        {
            // Mã tạm, ngay sau đó đổi thành DT00001, DT00002...
            lenh.Parameters.AddWithValue("@code", Guid.NewGuid().ToString("N")[..20]);
            lenh.Parameters.AddWithValue("@title", deThi.TieuDe);
            lenh.Parameters.AddWithValue("@subject", deThi.MaMonHoc);
            lenh.Parameters.AddWithValue("@period", (object?)deThi.MaDotThi ?? DBNull.Value);
            lenh.Parameters.AddWithValue("@creator", deThi.NguoiTao);
            lenh.Parameters.AddWithValue("@type", deThi.KieuDe);
            lenh.Parameters.AddWithValue("@duration", deThi.SoPhut);
            lenh.Parameters.AddWithValue("@score", deThi.TongDiem);
            lenh.Parameters.AddWithValue("@notes", (object?)deThi.GhiChu ?? DBNull.Value);
            lenh.Parameters.AddWithValue("@status", TrangThaiDeThi.Nhap);
            lenh.Parameters.AddWithValue("@ban", tep?.SoBan ?? 0);
            id = Convert.ToInt32(lenh.ExecuteScalar());
        }

        using (var lenh = new MySqlCommand("UPDATE de_thi SET code = @code WHERE id = @id", ketNoi, giaoDich))
        {
            lenh.Parameters.AddWithValue("@code", $"DT{id:D5}");
            lenh.Parameters.AddWithValue("@id", id);
            lenh.ExecuteNonQuery();
        }

        if (tep != null) ThemBan(ketNoi, giaoDich, id, tep);
        ThemCauHoi(ketNoi, giaoDich, id, danhSachCauHoi);
        ThemLichSuDe(ketNoi, giaoDich, id, HanhDongDeThi.Tao, null, TrangThaiDeThi.Nhap, deThi.NguoiTao, null);

        var daTao = DocDeThi(ketNoi, giaoDich, id, true)
            ?? throw new InvalidOperationException("Không đọc được đề vừa tạo.");
        if (tep == null) LuuMoc(ketNoi, giaoDich, daTao);
        giaoDich.Commit();
        return daTao;
    }

    // Cập nhật đề: giữ ID của câu hỏi và đáp án khi sửa hoặc đổi thứ tự
    public DeThi? CapNhat(DeThi deThi, List<CauHoi> danhSachCauHoi, int maNguoiDung, BanPdf? tep = null, int? tuBan = null)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var giaoDich = ketNoi.BeginTransaction();

        DeThi? cu = null;
        if (tep == null)
        {
            var kho = new KhoLamViec(ketNoi, giaoDich);
            if (kho.GiaTri("SELECT id FROM de_thi WHERE id=@p0 AND phien_ban=@p1 FOR UPDATE", deThi.Id, deThi.PhienBan) == null) return null;
            cu = DocDeThi(ketNoi, giaoDich, deThi.Id, true);
            if (cu == null || cu.PhienBan != deThi.PhienBan) return null;
            if (new KhoLamViec(ketNoi, giaoDich).GiaTri("SELECT id FROM phien_ban_de_thi WHERE de_id=@p0 LIMIT 1", deThi.Id) == null)
                LuuMoc(ketNoi, giaoDich, cu);
        }
        using (var lenh = new MySqlCommand(
            "UPDATE de_thi SET title = @title, subject_id = @subject, exam_period_id = @period, " +
            "exam_type = @type, duration_minutes = @duration, total_score = @score, notes = @notes, " +
            "status=IF(@ban>0,'Draft',status),ban_pdf=@ban, phien_ban = phien_ban + 1 WHERE id = @id AND ban_pdf=@cu AND created_by = @nguoi " +
            "AND deleted_at IS NULL AND status = @trangThai AND status IN ('Draft', 'NeedsRevision') AND phien_ban = @phienBan", ketNoi, giaoDich))
        {
            lenh.Parameters.AddWithValue("@title", deThi.TieuDe);
            lenh.Parameters.AddWithValue("@subject", deThi.MaMonHoc);
            lenh.Parameters.AddWithValue("@period", (object?)deThi.MaDotThi ?? DBNull.Value);
            lenh.Parameters.AddWithValue("@type", deThi.KieuDe);
            lenh.Parameters.AddWithValue("@duration", deThi.SoPhut);
            lenh.Parameters.AddWithValue("@score", deThi.TongDiem);
            lenh.Parameters.AddWithValue("@notes", (object?)deThi.GhiChu ?? DBNull.Value);
            lenh.Parameters.AddWithValue("@id", deThi.Id);
            lenh.Parameters.AddWithValue("@nguoi", maNguoiDung);
            lenh.Parameters.AddWithValue("@trangThai", deThi.TrangThai);
            lenh.Parameters.AddWithValue("@phienBan", deThi.PhienBan);
            lenh.Parameters.AddWithValue("@ban", tep?.SoBan ?? 0);
            lenh.Parameters.AddWithValue("@cu", tep == null ? 0 : tep.SoBan - 1);
            // Chỉ thay câu hỏi khi đã cập nhật đúng phiên bản của giáo viên.
            if (lenh.ExecuteNonQuery() != 1) return null;
        }

        if (tep != null) ThemBan(ketNoi, giaoDich, deThi.Id, tep);
        ThemCauHoi(ketNoi, giaoDich, deThi.Id, danhSachCauHoi, cu?.CacCauHoi);
        ThemLichSuDe(ketNoi, giaoDich, deThi.Id, HanhDongDeThi.CapNhat, deThi.TrangThai, tep == null ? deThi.TrangThai : TrangThaiDeThi.Nhap, maNguoiDung, tep == null ? null : $"PDF V{tep.SoBan}");

        // Đọc lại trước khi nhả khóa để trả đúng phiên bản vừa ghi.
        var daLuu = DocDeThi(ketNoi, giaoDich, deThi.Id, true)
            ?? throw new InvalidOperationException("Không đọc được đề vừa sửa.");
        if (tep == null) LuuMoc(ketNoi, giaoDich, daLuu, tuBan);
        giaoDich.Commit();
        return daLuu;
    }

    // Đổi trạng thái + ghi lịch sử. Trả false nếu đề đã bị đổi trạng thái bởi người khác.
    public bool DoiTrangThai(int maDeThi, int phienBan, string trangThaiCu, string trangThaiMoi, string hanhDong, int maNguoiDung, string? nhanXet)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var giaoDich = ketNoi.BeginTransaction();

        string phanBoSung = trangThaiMoi == TrangThaiDeThi.ChoDuyet ? ", submitted_at = NOW()"
                     : trangThaiMoi == TrangThaiDeThi.DaDuyet ? ", approved_at = NOW(),ban_duyet=NULLIF(ban_pdf,0)"
                     : "";

        int soDong;
        using (var lenh = new MySqlCommand(
            "UPDATE de_thi SET phien_ban = phien_ban + 1, status = @to" + phanBoSung + " WHERE id = @id AND deleted_at IS NULL AND status = @from AND phien_ban = @phienBan", ketNoi, giaoDich))
        {
            lenh.Parameters.AddWithValue("@phienBan", phienBan);
            lenh.Parameters.AddWithValue("@to", trangThaiMoi);
            lenh.Parameters.AddWithValue("@id", maDeThi);
            lenh.Parameters.AddWithValue("@from", trangThaiCu);   // chặn 2 người đổi cùng lúc
            soDong = lenh.ExecuteNonQuery();
        }
        if (soDong == 0) return false;

        if (trangThaiMoi == TrangThaiDeThi.ChoDuyet)
        {
            using var gui = new MySqlCommand("UPDATE phien_ban_pdf t JOIN de_thi e ON e.id=t.de_id AND e.ban_pdf=t.so_ban SET t.luc_gui=NOW() WHERE e.id=@id AND t.luc_gui IS NULL", ketNoi, giaoDich);
            gui.Parameters.AddWithValue("@id", maDeThi);
            gui.ExecuteNonQuery();
        }
        ThemLichSuDe(ketNoi, giaoDich, maDeThi, hanhDong, trangThaiCu, trangThaiMoi, maNguoiDung, nhanXet);
        giaoDich.Commit();
        return true;
    }

    // ---------- HÀM PHỤ ----------

    private static void ThemLichSuDe(MySqlConnection ketNoi, MySqlTransaction giaoDich, int maDeThi,
        string hanhDong, string? tu, string den, int maNguoiDung, string? nhanXet)
    {
        using var lenh = new MySqlCommand(
            "INSERT INTO lich_su_de_thi (exam_id, action, from_status, to_status, performed_by, comment,phien_ban,ban_pdf) " +
            "SELECT id, @action, @from, @to, @user, @comment,phien_ban,NULLIF(ban_pdf,0) FROM de_thi WHERE id=@exam", ketNoi, giaoDich);
        lenh.Parameters.AddWithValue("@exam", maDeThi);
        lenh.Parameters.AddWithValue("@action", hanhDong);
        lenh.Parameters.AddWithValue("@from", (object?)tu ?? DBNull.Value);
        lenh.Parameters.AddWithValue("@to", den);
        lenh.Parameters.AddWithValue("@user", maNguoiDung);
        lenh.Parameters.AddWithValue("@comment", (object?)nhanXet ?? DBNull.Value);
        lenh.ExecuteNonQuery();
    }

    private static List<CauHoi> TaiCauHoi(MySqlConnection ketNoi, int maDeThi, MySqlTransaction giaoDich)
    {
        var danhSachCauHoi = new List<CauHoi>();

        using (var lenh = new MySqlCommand(
            "SELECT id, exam_id, order_no, content, question_type, difficulty, score,nguon,khoa_tron,nhom,doan_chung,tron_nhom " +
            "FROM cau_hoi WHERE exam_id = @id ORDER BY order_no", ketNoi, giaoDich))
        {
            lenh.Parameters.AddWithValue("@id", maDeThi);
            using var boDoc = lenh.ExecuteReader();
            while (boDoc.Read())
            {
                danhSachCauHoi.Add(new CauHoi
                {
                    Id = boDoc.GetInt32("id"),
                    MaDeThi = boDoc.GetInt32("exam_id"),
                    ThuTu = boDoc.GetInt32("order_no"),
                    NoiDung = boDoc.GetString("content"),
                    KieuCauHoi = boDoc.GetString("question_type"),
                    DoKho = boDoc.GetString("difficulty"),
                    Nguon = boDoc["nguon"] as int?,
                    KhoaTron = boDoc.GetBoolean("khoa_tron"),
                    Nhom = boDoc.GetInt32("nhom"),
                    DoanChung = boDoc["doan_chung"] as string,
                    TronNhom = boDoc.GetBoolean("tron_nhom"),
                    Diem = boDoc.GetDecimal("score")
                });
            }
        }

        if (danhSachCauHoi.Count == 0) return danhSachCauHoi;

        var theoMa = danhSachCauHoi.ToDictionary(cauHoi => cauHoi.Id);
        using (var lenh = new MySqlCommand(
            "SELECT o.id, o.question_id, o.label, o.content, o.is_correct " +
            "FROM dap_an o JOIN cau_hoi q ON q.id = o.question_id " +
            "WHERE q.exam_id = @id ORDER BY o.question_id, o.label", ketNoi, giaoDich))
        {
            lenh.Parameters.AddWithValue("@id", maDeThi);
            using var boDoc = lenh.ExecuteReader();
            while (boDoc.Read())
            {
                theoMa[boDoc.GetInt32("question_id")].CacDapAn.Add(new DapAn
                {
                    Id = boDoc.GetInt32("id"),
                    MaCauHoi = boDoc.GetInt32("question_id"),
                    Nhan = boDoc.GetString("label"),
                    NoiDung = boDoc.GetString("content"),
                    Dung = boDoc.GetBoolean("is_correct")
                });
            }
        }

        return danhSachCauHoi;
    }

    private static DeThi DocDuLieu(MySqlDataReader boDoc)
    {
        int dotThi = boDoc.GetOrdinal("exam_period_id");
        int ghiChu = boDoc.GetOrdinal("notes");
        int daGui = boDoc.GetOrdinal("submitted_at");
        int daDuyet = boDoc.GetOrdinal("approved_at");
        int tenDotThi = boDoc.GetOrdinal("period_name");

        return new DeThi
        {
            Id = boDoc.GetInt32("id"),
            Ma = boDoc.GetString("code"),
            TieuDe = boDoc.GetString("title"),
            MaMonHoc = boDoc.GetInt32("subject_id"),
            MaDotThi = boDoc.IsDBNull(dotThi) ? null : boDoc.GetInt32(dotThi),
            NguoiTao = boDoc.GetInt32("created_by"),
            KieuDe = boDoc.GetString("exam_type"),
            SoPhut = boDoc.GetInt32("duration_minutes"),
            TongDiem = boDoc.GetDecimal("total_score"),
            GhiChu = boDoc.IsDBNull(ghiChu) ? null : boDoc.GetString(ghiChu),
            TrangThai = boDoc.GetString("status"),
            LucGui = boDoc.IsDBNull(daGui) ? null : boDoc.GetDateTime(daGui),
            LucDuyet = boDoc.IsDBNull(daDuyet) ? null : boDoc.GetDateTime(daDuyet),
            LucTao = boDoc.GetDateTime("created_at"),
            BanPdf = boDoc.GetInt32("ban_pdf"),
            BanDuyet = boDoc["ban_duyet"] is DBNull ? null : boDoc.GetInt32("ban_duyet"),
            TenKhoa = boDoc.GetString("ten_khoa"),
            MaKhoa = boDoc.GetInt32("khoa_id"),
            TenBoMon = boDoc.GetString("ten_bm"),
            NamHoc = boDoc["academic_year"] as string,
            HocKy = boDoc["semester"] is DBNull ? null : boDoc.GetInt32("semester"),
            PhienBan = boDoc.GetInt32("phien_ban"),
            LucCapNhat = boDoc.GetDateTime("updated_at"),
            MaMon = boDoc.GetString("subject_code"),
            TenMonHoc = boDoc.GetString("subject_name"),
            MaBoMon = boDoc.GetInt32("department_id"),
            TenDotThi = boDoc.IsDBNull(tenDotThi) ? null : boDoc.GetString(tenDotThi),
            TenNguoiTao = boDoc.GetString("creator_name"),
            SoCauHoi = boDoc.GetInt32("question_count")
        };
    }

    // Ghi một dòng lịch sử mà không đổi trạng thái (ví dụ: kiểm tra hợp lệ)
    public void ThemLichSu(int maDeThi, string hanhDong, string trangThai, int maNguoiDung, string? nhanXet)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var giaoDich = ketNoi.BeginTransaction();
        ThemLichSuDe(ketNoi, giaoDich, maDeThi, hanhDong, trangThai, trangThai, maNguoiDung, nhanXet);
        giaoDich.Commit();
    }
    // Ghi nhật ký in; nếu là lần in đầu tiên thì chuyển đề sang Printed. Tất cả trong một transaction.
    public void GhiNhanIn(int maDeThi, string trangThaiHienTai, int maNguoiDung, int soBan, string loaiDauRa, int? banPdf, string? lyDo)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var giaoDich = ketNoi.BeginTransaction();

        // Khóa đề trước khi xác định đây có phải là lần in lại hay không.
        using (var khoa = new MySqlCommand("SELECT status FROM de_thi WHERE id=@id AND (ban_duyet <=> @ban) FOR UPDATE", ketNoi, giaoDich))
        {
            khoa.Parameters.AddWithValue("@id", maDeThi);
            khoa.Parameters.AddWithValue("@ban", (object?)banPdf ?? DBNull.Value);
            if (khoa.ExecuteScalar() as string != trangThaiHienTai)
                throw new InvalidOperationException("Hãy tải lại trạng thái in.");
        }
        using (var lenh = new MySqlCommand(
            "INSERT INTO nhat_ky_in (exam_id, printed_by, copies, output_type,ban_pdf,ly_do) " +
            "VALUES (@exam, @user, @copies, @type,@ban,@lydo)", ketNoi, giaoDich))
        {
            lenh.Parameters.AddWithValue("@exam", maDeThi);
            lenh.Parameters.AddWithValue("@user", maNguoiDung);
            lenh.Parameters.AddWithValue("@ban", (object?)banPdf ?? DBNull.Value);
            lenh.Parameters.AddWithValue("@lydo", (object?)lyDo ?? DBNull.Value);
            lenh.Parameters.AddWithValue("@copies", soBan);
            lenh.Parameters.AddWithValue("@type", loaiDauRa);
            lenh.ExecuteNonQuery();
        }

        string tu = trangThaiHienTai;
        if (trangThaiHienTai == TrangThaiDeThi.SanSangIn)
        {
            using var lenh = new MySqlCommand(
                "UPDATE de_thi SET phien_ban = phien_ban + 1, status = 'Printed' WHERE id = @id AND status = 'ReadyToPrint'", ketNoi, giaoDich);
            lenh.Parameters.AddWithValue("@id", maDeThi);
            // 0 dòng nghĩa là người khác vừa in đề này trước, coi như đây là lần in bổ sung
            if (lenh.ExecuteNonQuery() == 0) tu = TrangThaiDeThi.DaIn;
        }

        string cachThuc = loaiDauRa == "Print" ? "in trực tiếp" : "xuất PDF";
        ThemLichSuDe(ketNoi, giaoDich, maDeThi, HanhDongDeThi.In, tu, TrangThaiDeThi.DaIn, maNguoiDung, $"{soBan} bản, {cachThuc}" + (banPdf == null ? "" : $", PDF V{banPdf}") + (lyDo == null ? "" : $", {lyDo}"));

        giaoDich.Commit();
    }

    private static void ThemBan(MySqlConnection ketNoi, MySqlTransaction giaoDich, int id, BanPdf ban)
    {
        using var lenh = new MySqlCommand("""
            INSERT INTO phien_ban_pdf(de_id,so_ban,tieu_de,thu_muc,bam_de,bam_dap_an)
            VALUES(@id,@ban,@ten,@muc,@de,@dapAn)
            """, ketNoi, giaoDich);
        lenh.Parameters.AddWithValue("@id", id);
        lenh.Parameters.AddWithValue("@ban", ban.SoBan);
        lenh.Parameters.AddWithValue("@ten", ban.TieuDe);
        lenh.Parameters.AddWithValue("@muc", ban.ThuMuc);
        lenh.Parameters.AddWithValue("@de", ban.BamDe);
        lenh.Parameters.AddWithValue("@dapAn", (object?)ban.BamDapAn ?? DBNull.Value);
        lenh.ExecuteNonQuery();
    }

    public List<BanPdf> CacBan(int id)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand("SELECT so_ban,tieu_de,luc_tao,luc_gui,thu_muc,bam_de,bam_dap_an FROM phien_ban_pdf WHERE de_id=@id ORDER BY so_ban DESC", ketNoi);
        lenh.Parameters.AddWithValue("@id", id);
        using var doc = lenh.ExecuteReader();
        var danhSach = new List<BanPdf>();
        while (doc.Read())
            danhSach.Add(new(doc.GetInt32(0), doc.GetString(1), doc.GetDateTime(2),
                doc.IsDBNull(3) ? null : doc.GetDateTime(3), doc.GetString(4), doc.GetString(5), doc[6] as string));
        return danhSach;
    }

    public object LichSuIn(string tuKhoa, int trang)
    {
        using var ketNoi = _csdl.TaoKetNoi();
        using var lenh = new MySqlCommand("""
            SELECT e.code,e.title,u.full_name,n.printed_at,n.copies,n.output_type,n.ban_pdf,n.ly_do
            FROM nhat_ky_in n JOIN de_thi e ON e.id=n.exam_id JOIN nguoi_dung u ON u.id=n.printed_by
            WHERE e.code LIKE @tu OR e.title LIKE @tu OR u.full_name LIKE @tu
            ORDER BY n.id DESC LIMIT 21 OFFSET @boQua
            """, ketNoi);
        lenh.Parameters.AddWithValue("@tu", "%" + tuKhoa + "%");
        lenh.Parameters.AddWithValue("@boQua", (trang - 1) * 20);
        using var doc = lenh.ExecuteReader();
        var dong = new List<object>();
        while (doc.Read())
            dong.Add(new
            {
                ma = doc.GetString(0),
                ten = doc.GetString(1),
                nguoi = doc.GetString(2),
                luc = doc.GetDateTime(3),
                soBan = doc.GetInt32(4),
                loai = doc.GetString(5),
                ban = doc.IsDBNull(6) ? (int?)null : doc.GetInt32(6),
                lyDo = doc[7] as string
            });
        return new { conTiep = dong.Count > 20, danhSach = dong.Take(20) };
    }
}
