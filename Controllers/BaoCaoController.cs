using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Services;
using ClosedXML.Excel;

namespace QuanLyDeThiAPI.Controllers;

[ApiController, Authorize(Roles = "Admin,TruongBoMon,GiaoVien,KhaoThi"), Route("api/bao-cao")]
public class BaoCaoController(TroGiupCSDL cs, NguoiDungRepository users) : ControllerBase
{
    int Toi => int.Parse(User.FindFirst("sub")!.Value);
    int BoMon => users.LayTheoId(Toi)?.MaBoMon ?? -1;
    bool CaTruong => User.IsInRole("Admin") || User.IsInRole("KhaoThi");

    [HttpGet("loc")]
    public IActionResult Loc()
    {
        using var db = cs.TaoKetNoi();
        var k = new KhoLamViec(db);
        int bm = CaTruong ? 0 : BoMon;
        return Ok(new
        {
            mon = k.Doc("SELECT m.id,m.name,m.department_id,b.khoa_id,b.name bo_mon,f.name khoa FROM mon_hoc m JOIN bo_mon b ON b.id=m.department_id JOIN khoa f ON f.id=b.khoa_id WHERE (@p0=0 OR m.department_id=@p0) AND m.is_active=1", bm),
            gv = k.Doc("SELECT u.id,u.full_name,u.department_id FROM nguoi_dung u JOIN vai_tro v ON v.id=u.role_id WHERE v.name='GiaoVien' AND u.is_locked=0 AND (@p0=0 OR u.department_id=@p0) AND (@p1=0 OR u.id=@p1)", bm, User.IsInRole("GiaoVien") ? Toi : 0),
            dot = k.Doc("SELECT id,name,academic_year,semester,is_closed FROM dot_thi ORDER BY id DESC")
        });
    }

    public record Giao(int Mon, int Nguoi, int Dot, int So, DateOnly Han);
    [HttpPost, Authorize(Roles = "Admin,TruongBoMon")]
    public IActionResult PhanCong(Giao g)
    {
        if (g.So is < 1 or > 100 || g.Han.Year < 2000) return BadRequest();
        using var db = cs.TaoKetNoi();
        var k = new KhoLamViec(db);
        if (k.GiaTri("SELECT m.id FROM mon_hoc m JOIN nguoi_dung u ON u.department_id=m.department_id JOIN vai_tro v ON u.role_id=v.id JOIN dot_thi d ON d.id=@p2 WHERE m.id=@p0 AND u.id=@p1 AND v.name='GiaoVien' AND u.is_locked=0 AND m.is_active=1 AND d.is_closed=0 AND (@p3=0 OR m.department_id=@p3)", g.Mon, g.Nguoi, g.Dot, CaTruong ? 0 : BoMon) == null)
            return BadRequest(new { message = "Kiểm tra bộ môn, giáo viên và đợt thi đang mở." });
        k.Ghi("INSERT INTO phan_cong_ra_de(mon,nguoi,dot,so_de,han,giao_boi) VALUES(@p0,@p1,@p2,@p3,@p4,@p5) ON DUPLICATE KEY UPDATE so_de=@p3,han=@p4,giao_boi=@p5", g.Mon, g.Nguoi, g.Dot, g.So, g.Han.ToDateTime(TimeOnly.MinValue), Toi);
        return Ok();
    }

    [HttpGet]
    public IActionResult BaoCao(int mon = 0, int dot = 0, int gv = 0, bool excel = false, int bm = 0, int khoa = 0)
    {
        using var db = cs.TaoKetNoi();
        var k = new KhoLamViec(db);
        if (!CaTruong) bm = BoMon;
        if (User.IsInRole("GiaoVien")) gv = Toi;
        var args = new object[] { bm, mon, dot, gv, khoa };
        string loc = " WHERE (@p0=0 OR m.department_id=@p0) AND (@p1=0 OR m.id=@p1) AND (@p2=0 OR d.id=@p2) AND (@p3=0 OR u.id=@p3) AND (@p4=0 OR b.khoa_id=@p4)";
        string tu = " FROM de_thi e JOIN mon_hoc m ON m.id=e.subject_id JOIN bo_mon b ON b.id=m.department_id JOIN nguoi_dung u ON u.id=e.created_by LEFT JOIN dot_thi d ON d.id=e.exam_period_id ";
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
        if (User.IsInRole("Admin")) data["Nhật ký gần nhất"] = k.Doc("SELECT created_at 'Thời gian',user_id 'Người dùng',action 'Thao tác',entity_type 'Đối tượng',ket_qua 'Kết quả' FROM nhat_ky_hoat_dong ORDER BY id DESC LIMIT 1000");
        if (!excel) return Ok(data);
        using var wb = new XLWorkbook();
        foreach (var (ten, rows) in data)
        {
            var s = wb.AddWorksheet(ten);
            s.Cell(1, 1).Value = ten + " · " + DateTime.Now.ToString("dd/MM/yyyy HH:mm") + " · Người xuất #" + Toi;
            if (rows.Count == 0) { s.Cell(3, 1).Value = "Không có dữ liệu"; continue; }
            int i = 2;
            foreach (var row in rows)
            {
                int j = 1;
                foreach (var (key, value) in row)
                {
                    if (i == 2) s.Cell(2, j).Value = key;
                    var cell = s.Cell(i + 1, j++);
                    if (value is DateTime time) cell.Value = time;
                    else if (value is int or long or ulong) cell.Value = Convert.ToDouble(value);
                    else cell.Value = value?.ToString() ?? "";
                }
                i++;
            }
            s.Row(2).Style.Font.Bold = true;
            s.Row(2).Style.Fill.BackgroundColor = XLColor.LightBlue;
            s.Range(2, 1, i, rows[0].Count).SetAutoFilter();
            s.Columns(1, rows[0].Count).Width = 24;
            s.SheetView.FreezeRows(2);
        }
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), TepCauHoiService.Excel, "Bao-cao.xlsx");
    }
}
