using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Services;
using System.Text.Json;

namespace QuanLyDeThiAPI.Repositories;

public class MaDeRepository(TroGiupCSDL cs)
{
    const string Ban = "(SELECT id FROM phien_ban_de_thi WHERE de_id=@p0 ORDER BY so DESC LIMIT 1)";
    public string? ThuTu(int id, int ma)
    {
        using var db = cs.TaoKetNoi();
        return new KhoLamViec(db).GiaTri("SELECT thu_tu FROM ma_de_thi WHERE ban=" + Ban + " AND ma=@p1", id, ma) as string;
    }

    public List<Dictionary<string, object?>> Lay(int id, bool duLieu)
    {
        using var db = cs.TaoKetNoi();
        return new KhoLamViec(db).Doc("SELECT ma" + (duLieu ? ",thu_tu" : "") + " FROM ma_de_thi WHERE ban=" + Ban + " ORDER BY ma", id);
    }
    public void Ghi(DeThi d, Tron t, List<string> ds)
    {
        int id = d.Id;
        using var db = cs.TaoKetNoi();
        using var tx = db.BeginTransaction();
        var k = new KhoLamViec(db, tx);
        if (d.PhienBan != t.PhienBan || k.GiaTri("SELECT id FROM de_thi WHERE id=@p0 AND phien_ban=@p1 FOR UPDATE", id, t.PhienBan) == null)
            throw new LoiNghiepVu("Đề đã thay đổi", 409);
        var ban = k.GiaTri("SELECT " + Ban, id);
        if (ban == null || ban == DBNull.Value) throw new LoiNghiepVu("Bấm Lưu để tạo mốc nội dung trước khi trộn.");
        k.Ghi("DELETE FROM ma_de_thi WHERE ban=@p0", ban);

        for (int i = 0; i < ds.Count; i++) k.Ghi("INSERT INTO ma_de_thi(ban,ma,thu_tu) VALUES(@p0,@p1,@p2)", ban, t.Dau + i, ds[i]);
        tx.Commit();
    }
}
