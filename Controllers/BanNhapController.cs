using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.Repositories;
using System.Text.Json;

namespace QuanLyDeThiAPI.Controllers;

[ApiController, Authorize(Roles = "GiaoVien"), Route("api/soan")]
public class BanNhapController(TroGiupCSDL cs, DeThiRepository de) : ControllerBase
{
    int Toi => int.Parse(User.FindFirst("sub")!.Value);
    public record Nhap(long Lan, int? PhienBan, JsonElement Data);

    [HttpGet("{id:int}/nhap")]
    public IActionResult Doc(int id)
    {
        using var db = cs.TaoKetNoi();
        var r = new KhoLamViec(db).Doc("SELECT lan,du_lieu,luc_luu FROM ban_nhap_de_thi WHERE nguoi=@p0 AND de_id=@p1", Toi, id);
        return Ok(r.FirstOrDefault() ?? new() { ["lan"] = 0 });
    }

    [HttpPut("{id:int}/nhap")]
    public IActionResult Luu(int id, Nhap n)
    {
        using var db = cs.TaoKetNoi();
        using var tx = db.BeginTransaction();
        var k = new KhoLamViec(db, tx);
        bool xoa = n.Data.ValueKind == JsonValueKind.Null;
        if (id < 0 || (!xoa && n.Data.ValueKind != JsonValueKind.Object)) return BadRequest();
        if (id > 0 && !xoa && k.GiaTri("SELECT id FROM de_thi WHERE id=@p0 AND created_by=@p1 AND phien_ban=@p2 AND status IN ('Draft','NeedsRevision') AND ban_pdf=0 FOR UPDATE", id, Toi, n.PhienBan) == null)
            return Conflict(new { message = "Đề đã thay đổi. Hãy tải lại trước khi lưu." });
        string? s = xoa ? null : n.Data.GetRawText();
        if (s?.Length > 6000000) return BadRequest(new { message = "Bản nháp quá lớn." });
        k.Ghi("INSERT IGNORE INTO ban_nhap_de_thi(nguoi,de_id,lan) VALUES(@p0,@p1,0)", Toi, id);
        if (k.Ghi("UPDATE ban_nhap_de_thi SET lan=lan+1,du_lieu=@p0 WHERE nguoi=@p1 AND de_id=@p2 AND lan=@p3", s, Toi, id, n.Lan) != 1)
            return Conflict(new { message = "Tab khác đã lưu nháp. Bản trong tab này vẫn được giữ." });
        tx.Commit();
        return Ok(new { lan = n.Lan + 1 });
    }

    [HttpGet("{id:int}/moc")]
    public IActionResult LichSu(int id, int? so = null)
    {
        if (de.LayTheoId(id)?.NguoiTao != Toi) return NotFound();
        if (so.HasValue) return Ok(de.BanCu(id, so.Value));
        using var db = cs.TaoKetNoi();
        return Ok(new KhoLamViec(db).Doc("SELECT so,luc_tao,tu_ban FROM phien_ban_de_thi WHERE de_id=@p0 ORDER BY so DESC", id));
    }
}
