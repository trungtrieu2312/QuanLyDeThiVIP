using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Services;
using System.Text.Json;

namespace QuanLyDeThiAPI.Repositories;

public class BanNhapRepository(TroGiupCSDL cs)
{
    public object Doc(int toi, int id)
    {
        using var db = cs.TaoKetNoi();
        return new KhoLamViec(db).Doc("SELECT lan,du_lieu,luc_luu FROM ban_nhap_de_thi WHERE nguoi=@p0 AND de_id=@p1", toi, id).FirstOrDefault() ?? new() { ["lan"] = 0 };
    }
    public bool Luu(int toi, int id, Nhap n, string? s)
    {
        using var db = cs.TaoKetNoi();
        using var tx = db.BeginTransaction();
        var k = new KhoLamViec(db, tx);
        if (id > 0 && k.GiaTri("SELECT id FROM de_thi WHERE id=@p0 AND created_by=@p1 AND deleted_at IS NULL AND (@p3=1 OR (phien_ban=@p2 AND status IN ('Draft','NeedsRevision') AND ban_pdf=0)) FOR UPDATE", id, toi, n.PhienBan, s == null ? 1 : 0) == null) return false;
        k.Ghi("INSERT IGNORE INTO ban_nhap_de_thi(nguoi,de_id,lan) VALUES(@p0,@p1,0)", toi, id);
        if (k.Ghi("UPDATE ban_nhap_de_thi SET lan=lan+1,du_lieu=@p0 WHERE nguoi=@p1 AND de_id=@p2 AND lan=@p3", s, toi, id, n.Lan) != 1) return false;
        tx.Commit(); return true;
    }
    public object Moc(int id)
    {
        using var db = cs.TaoKetNoi();
        return new KhoLamViec(db).Doc("SELECT so,luc_tao,tu_ban FROM phien_ban_de_thi WHERE de_id=@p0 ORDER BY so DESC", id);
    }
}
