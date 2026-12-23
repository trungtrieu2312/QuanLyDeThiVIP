using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Services;
using System.Text.Json;

namespace QuanLyDeThiAPI.Repositories;

public class BaoCaoRepository(TroGiupCSDL cs, PhanQuyenService quyen)
{
    int Toi => quyen.Toi;
    bool CaTruong => quyen.CaTruong;
    int BoMon => quyen.BoMon;
    public object Loc()
    {
        using var db = cs.TaoKetNoi();
        var k = new KhoLamViec(db);
        int bm = CaTruong ? 0 : BoMon;
        return new
        {
            mon = k.Doc("SELECT m.id,m.name,m.department_id,b.khoa_id,b.name bo_mon,f.name khoa FROM mon_hoc m JOIN bo_mon b ON b.id=m.department_id JOIN khoa f ON f.id=b.khoa_id WHERE (@p0=0 OR m.department_id=@p0) AND m.is_active=1", bm),
            gv = k.Doc("SELECT u.id,u.full_name,u.department_id FROM nguoi_dung u JOIN vai_tro v ON v.id=u.role_id WHERE v.name='GiaoVien' AND u.is_locked=0 AND (@p0=0 OR u.department_id=@p0) AND (@p1=0 OR u.id=@p1)", bm, quyen.GiaoVien ? Toi : 0),
            dot = k.Doc("SELECT id,name,academic_year,semester,is_closed FROM dot_thi ORDER BY id DESC")
        };
    }

    public bool PhanCong(Giao g)
    {
        using var db = cs.TaoKetNoi();
        var k = new KhoLamViec(db);
        if (k.GiaTri("SELECT m.id FROM mon_hoc m JOIN nguoi_dung u ON u.department_id=m.department_id JOIN vai_tro v ON u.role_id=v.id JOIN dot_thi d ON d.id=@p2 WHERE m.id=@p0 AND u.id=@p1 AND v.name='GiaoVien' AND u.is_locked=0 AND m.is_active=1 AND d.is_closed=0 AND (@p3=0 OR m.department_id=@p3)", g.Mon, g.Nguoi, g.Dot, CaTruong ? 0 : BoMon) == null)
            return false;
        k.Ghi("INSERT INTO phan_cong_ra_de(mon,nguoi,dot,so_de,han,giao_boi) VALUES(@p0,@p1,@p2,@p3,@p4,@p5) ON DUPLICATE KEY UPDATE so_de=@p3,han=@p4,giao_boi=@p5", g.Mon, g.Nguoi, g.Dot, g.So, g.Han.ToDateTime(TimeOnly.MinValue), Toi);
        return true;
    }

    public Dictionary<string, List<Dictionary<string, object?>>> BaoCao(int mon, int dot, int gv, int bm, int khoa)
    {
        using var db = cs.TaoKetNoi();
        var k = new KhoLamViec(db);
        if (!CaTruong) bm = BoMon;
        if (quyen.GiaoVien) gv = Toi;
        var args = new object[] { bm, mon, dot, gv, khoa };
        string loc = " WHERE (@p0=0 OR m.department_id=@p0) AND (@p1=0 OR m.id=@p1) AND (@p2=0 OR d.id=@p2) AND (@p3=0 OR u.id=@p3) AND (@p4=0 OR b.khoa_id=@p4)";
        string tu = " FROM de_thi e JOIN mon_hoc m ON m.id=e.subject_id AND e.deleted_at IS NULL JOIN bo_mon b ON b.id=m.department_id JOIN nguoi_dung u ON u.id=e.created_by LEFT JOIN dot_thi d ON d.id=e.exam_period_id ";
        var data = new Dictionary<string, List<Dictionary<string, object?>>>();
        data["Tiến độ"] = k.Doc("""
            SELECT b.name 'Bộ môn',m.name 'Môn',d.name 'Đợt',u.full_name 'Giáo viên',p.so_de 'Yêu cầu',
            (SELECT COUNT(*) FROM de_thi e WHERE e.created_by=u.id AND e.subject_id=m.id AND e.exam_period_id=d.id AND e.status IN ('Pending','Approved','ReadyToPrint','Printed')) 'Đã nộp',p.han 'Hạn nộp'
            FROM phan_cong_ra_de p JOIN mon_hoc m ON m.id=p.mon JOIN bo_mon b ON b.id=m.department_id JOIN nguoi_dung u ON u.id=p.nguoi JOIN dot_thi d ON d.id=p.dot
            """ + loc + " ORDER BY p.han", args);
        foreach (var x in data["Tiến độ"]) x["Tình trạng"] = Convert.ToInt32(x["Đã nộp"]) >= Convert.ToInt32(x["Yêu cầu"]) ? "Đủ" : (DateTime)x["Hạn nộp"]! < DateTime.Today ? "Quá hạn" : "Chưa đủ";
        data["Tổng hợp"] = k.Doc("SELECT b.name 'Bộ môn',m.name 'Môn',u.full_name 'Giáo viên',e.status 'Trạng thái',COUNT(*) 'Số đề'" + tu + loc + " GROUP BY b.id,m.id,u.id,e.status", args);
        data["Đề thi"] = k.Doc("SELECT e.code 'Mã',e.title 'Đề',b.name 'Bộ môn',m.name 'Môn',u.full_name 'Giáo viên',d.name 'Đợt',e.status 'Trạng thái',e.submitted_at 'Lúc nộp'" + tu + loc, args);
        if (CaTruong) data["Lịch sử in"] = k.Doc("SELECT e.code 'Mã',m.name 'Môn',n.copies 'Số bản',n.output_type 'Loại',n.printed_at 'Thời gian',n.ly_do 'Ghi chú'" + tu + " JOIN nhat_ky_in n ON n.exam_id=e.id" + loc, args);
        data["Đã duyệt"] = data["Đề thi"].Where(r => r["Trạng thái"] as string is "Approved" or "Printed" or "ReadyToPrint").ToList();
        data["Cần chỉnh sửa"] = data["Đề thi"].Where(r => r["Trạng thái"] as string == "NeedsRevision").ToList();
        if (!CaTruong) data["Ngân hàng theo môn"] = k.Doc("""
            SELECT m.name 'Môn',c.ten 'Chương',q.loai 'Loại',q.muc 'Mức',COUNT(*) 'Số câu'
            FROM ngan_hang_cau_hoi q JOIN chuong_mon_hoc c ON c.id=q.chuong JOIN mon_hoc m ON m.id=c.mon
            WHERE m.department_id=@p0 AND (@p1=0 OR m.id=@p1) AND (q.nguoi=@p2 OR q.trang_thai='Shared')
            AND q.trang_thai<>'Archived' GROUP BY m.id,c.id,q.loai,q.muc
            """, bm, mon, Toi);
        if (quyen.Admin) data["Nhật ký gần nhất"] = k.Doc("SELECT created_at 'Thời gian',user_id 'Người dùng',action 'Thao tác',entity_type 'Đối tượng',ket_qua 'Kết quả' FROM nhat_ky_hoat_dong ORDER BY id DESC LIMIT 1000");

        return data;
    }
}
