using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Services;
using System.Text.Json;

namespace QuanLyDeThiAPI.Controllers;

[ApiController, Authorize(Roles = "GiaoVien,TruongBoMon"), Route("api/kho")]
public class NganHangController(TroGiupCSDL cs, NguoiDungRepository users, MonHocRepository monHoc) : ControllerBase
{
    int Toi => int.Parse(User.FindFirst("sub")!.Value);
    bool Truong => User.IsInRole("TruongBoMon");
    static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    bool Duoc(int mon) => monHoc.LayTheoId(mon) is { DangHoatDong: true } m && users.LayTheoId(Toi)?.MaBoMon == m.MaBoMon;
    const string Nguon = " FROM ngan_hang_cau_hoi q JOIN chuong_mon_hoc c ON c.id=q.chuong WHERE c.mon=@p0 AND (q.nguoi=@p1 OR q.trang_thai='Shared' OR (@p2=1 AND q.trang_thai='Pending')) AND q.trang_thai<>'Archived'";
    [HttpGet("{mon:int}")]
    public IActionResult DanhSach(int mon)
    {
        if (!Duoc(mon)) return Forbid();
        using var db = cs.TaoKetNoi();
        var k = new KhoLamViec(db);
        return Ok(new
        {
            chuong = k.Doc("SELECT id,ten FROM chuong_mon_hoc WHERE mon=@p0 ORDER BY ten", mon),
            cau = k.Doc("SELECT q.*,c.ten,(SELECT COUNT(*) FROM cau_hoi h WHERE h.nguon=q.id) da_dung" + Nguon + " ORDER BY q.id DESC", mon, Toi, Truong),
            mau = k.Doc("SELECT * FROM ma_tran_de WHERE mon=@p0 AND nguoi=@p1 ORDER BY id DESC", mon, Toi)
        });
    }

    [HttpPost("{mon:int}/chuong")]
    public IActionResult ThemChuong(int mon, [FromBody] string ten)
    {
        if (!Duoc(mon)) return Forbid();
        if (ten.Trim().Length is 0 or > 150) return BadRequest();
        using var db = cs.TaoKetNoi();
        var k = new KhoLamViec(db);
        return k.Ghi("INSERT IGNORE INTO chuong_mon_hoc(mon,ten) VALUES(@p0,@p1)", mon, ten.Trim()) == 1 ? Ok() : Conflict(new { message = "Chương đã tồn tại" });
    }
    public record Dong(int Id, int Lan, int Chuong, int Muc, YeuCauCauHoi Cau);
    [HttpPost("{mon:int}/cau")]
    public IActionResult Luu(int mon, List<Dong> ds)
    {
        if (!Duoc(mon)) return Forbid();
        if (ds.Count is 0 or > 1000) return BadRequest();
        using var db = cs.TaoKetNoi();
        using var tx = db.BeginTransaction();
        var k = new KhoLamViec(db, tx);
        k.GiaTri("SELECT id FROM mon_hoc WHERE id=@p0 FOR UPDATE", mon);
        var ten = k.Doc("SELECT q.id,JSON_UNQUOTE(JSON_EXTRACT(q.du_lieu,'$.content')) nd" + Nguon, mon, Toi, Truong)
            .ToDictionary(x => Convert.ToInt32(x["id"]), x => x["nd"]!.ToString()!.Trim());
        foreach (var d in ds)
        {
            d.Cau.Nguon = null;
            var loi = TaoDeService.Loi(d.Cau);
            if (loi != null) return BadRequest(new { message = loi });
            if (d.Muc is < 1 or > 4 || k.GiaTri("SELECT id FROM chuong_mon_hoc WHERE id=@p0 AND mon=@p1", d.Chuong, mon) == null)
                return BadRequest(new { message = "Kiểm tra chương và mức nhận thức" });
            if (ten.Any(x => x.Key != d.Id && string.Equals(x.Value, d.Cau.NoiDung.Trim(), StringComparison.OrdinalIgnoreCase)))
                return Conflict(new { message = "Câu hỏi trùng nội dung. Chưa lưu lô nhập." });
            var data = JsonSerializer.Serialize(d.Cau, Web);
            if (data.Length > 4000000) return BadRequest(new { message = "Câu hỏi quá lớn" });
            int id = d.Id;
            if (id == 0) id = k.Them("INSERT INTO ngan_hang_cau_hoi(chuong,muc,loai,du_lieu,nguoi) VALUES(@p0,@p1,@p2,@p3,@p4)", d.Chuong, d.Muc, d.Cau.KieuCauHoi, data, Toi);
            else if (!ten.ContainsKey(id) || k.Ghi("UPDATE ngan_hang_cau_hoi SET chuong=@p0,muc=@p1,loai=@p2,du_lieu=@p3,lan=lan+1,trang_thai='Private' WHERE id=@p4 AND nguoi=@p5 AND lan=@p6", d.Chuong, d.Muc, d.Cau.KieuCauHoi, data, id, Toi, d.Lan) != 1)
                return Conflict(new { message = "Câu đã thay đổi hoặc không thuộc bạn" });
            ten[id] = d.Cau.NoiDung.Trim();
        }
        tx.Commit();
        return Ok(new { so = ds.Count });
    }

    [HttpPut("{mon:int}/cau/{id:int}")]
    public IActionResult Duyet(int mon, int id, string den, int lan)
    {
        if (!Duoc(mon)) return Forbid();
        bool duyet = den is "Shared" or "Private";
        if (duyet ? !Truong : den is not ("Archived" or "Pending")) return Forbid();
        using var db = cs.TaoKetNoi();
        int n = new KhoLamViec(db).Ghi("UPDATE ngan_hang_cau_hoi q JOIN chuong_mon_hoc c ON c.id=q.chuong SET q.trang_thai=@p0,q.lan=q.lan+1 WHERE c.mon=@p1 AND q.id=@p2 AND q.lan=@p3 AND " +
            (duyet ? "q.trang_thai='Pending'" : "q.nguoi=@p4 AND q.trang_thai<>'Archived'"), den, mon, id, lan, Toi);
        return n == 1 ? Ok() : Conflict();
    }

    public record MaTran(string Ten, List<OMaTran> Dong, bool Luu);
    [HttpPost("{mon:int}/ma-tran")]
    public IActionResult Tao(int mon, MaTran m)
    {
        if (!Duoc(mon)) return Forbid();
        if (m.Dong.Count is 0 or > 200 || m.Dong.Any(o => o.So is < 1 or > 500 || o.Diem is <= 0 or > 100 || decimal.Round(o.Diem, 2) != o.Diem)
            || m.Dong.Sum(o => o.So) > 500 || m.Dong.Sum(o => o.So * o.Diem) > 999 || (m.Luu && m.Ten.Trim().Length is 0 or > 150))
            return BadRequest(new { message = "Kiểm tra tên, số câu (tối đa 500) và tổng điểm (tối đa 999)." });
        using var db = cs.TaoKetNoi();
        var k = new KhoLamViec(db);
        var ds = k.Doc("SELECT q.*" + Nguon + " AND (q.nguoi=@p1 OR q.trang_thai='Shared')", mon, Toi, Truong);
        var ketQua = new List<YeuCauCauHoi>();
        foreach (var o in m.Dong)
        {
            var tap = ds.Where(x => Convert.ToInt32(x["chuong"]) == o.Chuong && Convert.ToInt32(x["muc"]) == o.Muc && (string)x["loai"]! == o.Loai).ToArray();
            if (tap.Length < o.So) return BadRequest(new { message = $"Chương #{o.Chuong}, mức {o.Muc} thiếu {o.So - tap.Length} câu. Không lấy trùng." });
            Random.Shared.Shuffle(tap);
            foreach (var row in tap.Take(o.So))
            {
                ds.Remove(row);
                var q = JsonSerializer.Deserialize<YeuCauCauHoi>((string)row["du_lieu"]!, Web)!;
                q.Nguon = (int)row["id"]!;
                q.Diem = o.Diem;
                ketQua.Add(q);
            }
        }
        if (m.Luu) k.Ghi("INSERT INTO ma_tran_de(mon,nguoi,ten,chi_tiet) VALUES(@p0,@p1,@p2,@p3)", mon, Toi, m.Ten.Trim(), JsonSerializer.Serialize(m.Dong, Web));
        return Ok(ketQua);
    }

    [HttpGet("{mon:int}/mau")]
    public IActionResult Mau(int mon, bool word = false)
    {
        if (!Duoc(mon)) return Forbid();
        using var db = cs.TaoKetNoi();
        var chuong = new KhoLamViec(db).Doc("SELECT ten FROM chuong_mon_hoc WHERE mon=@p0 ORDER BY ten", mon).Select(x => (string)x["ten"]!).ToArray();
        return File(TepCauHoiService.Tao(word, chuong), word ? "application/vnd.openxmlformats-officedocument.wordprocessingml.document" : TepCauHoiService.Excel, word ? "mau.docx" : "mau.xlsx");
    }

    [HttpPost("doc"), RequestSizeLimit(9000000)]
    public IActionResult Doc(IFormFile file)
    {
        try { return Ok(TepCauHoiService.Doc(file)); }
        catch (InvalidDataException e) { return BadRequest(new { message = e.Message }); }
        catch (Exception) { return BadRequest(new { message = "Không đọc được tài liệu. Kiểm tra định dạng và mẫu." }); }
    }
}
