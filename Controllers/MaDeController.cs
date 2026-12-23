using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Services;
using QuanLyDeThiAPI.Models;
using System.Text.Json;

namespace QuanLyDeThiAPI.Controllers;

[ApiController, Authorize(Roles = "GiaoVien,TruongBoMon,KhaoThi"), Route("api/ma-de/{id:int}")]
public class MaDeController(TroGiupCSDL cs, DeThiRepository de, NguoiDungRepository users) : ControllerBase
{
    int Toi => int.Parse(User.FindFirst("sub")!.Value);
    const string Ban = "(SELECT id FROM phien_ban_de_thi WHERE de_id=@p0 ORDER BY so DESC LIMIT 1)";
    public static bool ApDung(TroGiupCSDL cs, DeThi d, int ma)
    {
        using var db = cs.TaoKetNoi();
        if (new KhoLamViec(db).GiaTri("SELECT thu_tu FROM ma_de_thi WHERE ban=" + Ban + " AND ma=@p1", d.Id, ma) is not string s) return false;
        TaoDeService.ApDung(d, ma, JsonSerializer.Deserialize<ViTri[]>(s)!);
        return true;
    }
    [HttpGet]
    public IActionResult Doc(int id, int? ma = null)
    {
        var d = de.LayTheoId(id, ma != null);
        if (d == null) return NotFound();
        bool duoc = User.IsInRole("GiaoVien") ? d.NguoiTao == Toi :
            User.IsInRole("TruongBoMon") ? users.LayTheoId(Toi)?.MaBoMon == d.MaBoMon && d.TrangThai != "Draft" :
            ma == null && d.TrangThai is "Approved" or "ReadyToPrint" or "Printed";
        if (!duoc) return Forbid();
        if (ma.HasValue) return ApDung(cs, d, ma.Value) ? Ok(d) : NotFound();
        using var db = cs.TaoKetNoi();
        return Ok(new KhoLamViec(db).Doc("SELECT ma FROM ma_de_thi WHERE ban=" + Ban + " ORDER BY ma", id));
    }

    [HttpGet("dap-an"), Authorize(Roles = "GiaoVien,TruongBoMon")]
    public IActionResult DapAn(int id)
    {
        var d = de.LayTheoId(id, true);
        if (d == null || (User.IsInRole("GiaoVien") ? d.NguoiTao != Toi :
           users.LayTheoId(Toi)?.MaBoMon != d.MaBoMon || d.TrangThai == "Draft")) return NotFound();
        using var db = cs.TaoKetNoi();
        var rows = new KhoLamViec(db).Doc("SELECT ma,thu_tu FROM ma_de_thi WHERE ban=" + Ban + " ORDER BY ma", id);
        if (rows.Count == 0) return NotFound();
        using var wb = new ClosedXML.Excel.XLWorkbook();
        var sheet = wb.AddWorksheet("Đáp án");
        sheet.Cell(1, 1).Value = "Câu";
        int col = 1;
        foreach (var row in rows)
        {
            var map = JsonSerializer.Deserialize<ViTri[]>((string)row["thu_tu"]!)!;
            sheet.Cell(1, ++col).Value = "Mã " + row["ma"];
            for (int i = 0; i < map.Length; i++)
            {
                sheet.Cell(i + 2, 1).Value = i + 1;
                var q = d.CacCauHoi[map[i].Cau];
                int pos = Array.FindIndex(map[i].DapAn, j => q.CacDapAn[j].Dung);
                sheet.Cell(i + 2, col).Value = pos < 0 ? "TL" : ((char)('A' + pos)).ToString();
            }
        }
        sheet.Row(1).Style.Font.Bold = true;
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), TepCauHoiService.Excel, "Dap-an.xlsx");
    }

    public record Tron(int PhienBan, int Dau, int So, bool Cau, bool Dap, int[] Khoa);
    [HttpPost, Authorize(Roles = "GiaoVien")]
    public IActionResult Tao(int id, Tron t)
    {
        var d = de.LayTheoId(id, true);
        if (d == null || d.NguoiTao != Toi) return NotFound();
        if (d.BanPdf != 0 || !QuyTrinhDeThi.CoTheGiaoVienSua(d.TrangThai) || t.So is < 1 or > 50 || t.Dau is < 1 or > 9999 || (!t.Cau && !t.Dap)
           || QuyTrinhDeThi.KiemTraNoiDung(d).Count != 0 || t.Khoa.Any(x => x < 1 || x > d.CacCauHoi.Count))
            return BadRequest(new { message = "Kiểm tra đề, số mã (1–50), câu khóa và tổng điểm." });
        using var db = cs.TaoKetNoi();
        using var tx = db.BeginTransaction();
        var k = new KhoLamViec(db, tx);
        if (d.PhienBan != t.PhienBan || k.GiaTri("SELECT id FROM de_thi WHERE id=@p0 AND phien_ban=@p1 FOR UPDATE", id, t.PhienBan) == null)
            return Conflict(new { message = "Đề đã thay đổi." });
        var ban = k.GiaTri("SELECT " + Ban, id);
        if (ban == null || ban == DBNull.Value) return BadRequest(new { message = "Bấm Lưu để tạo mốc nội dung trước khi trộn." });
        k.Ghi("DELETE FROM ma_de_thi WHERE ban=@p0", ban);
        var tap = new HashSet<string>();
        for (int i = 0; i < t.So; i++)
        {
            string s;
            int lan = 0;
            do
            {
                if (++lan > 100) return BadRequest(new { message = "Không đủ hoán vị khác nhau. Giảm số mã hoặc mở khóa thêm câu." });
                s = JsonSerializer.Serialize(TaoDeService.Tron(d, t.Cau, t.Dap, t.Khoa));
            } while (!tap.Add(s));
            k.Ghi("INSERT INTO ma_de_thi(ban,ma,thu_tu) VALUES(@p0,@p1,@p2)", ban, t.Dau + i, s);
        }
        tx.Commit();
        return Ok();
    }
}
