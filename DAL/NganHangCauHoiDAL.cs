using System.Text.Json;

namespace QuanLyDeThiVIP.DAL;

public class NganHangCauHoiDAL(KetNoiCSDL cs, IPhamViTruyVan quyen)
{
    int Toi => quyen.Toi;
    bool Truong => quyen.Truong;
    static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
    const string Nguon = " FROM ngan_hang_cau_hoi q JOIN chuong_mon_hoc c ON c.id=q.chuong WHERE c.mon=@p0 AND (q.nguoi=@p1 OR q.trang_thai='Shared' OR (@p2=1 AND q.trang_thai='Pending')) AND q.trang_thai<>'Archived'";
    const string Chu = "JSON_UNQUOTE(JSON_EXTRACT(q.du_lieu,'$.content'))";
    public object MonHoc()
    {
        using var db = cs.TaoKetNoi();
        return new PhienLamViecDAL(db).Doc(
            "SELECT id, name FROM mon_hoc WHERE department_id=@p0 AND is_active=1 ORDER BY name, id",
            quyen.BoMon);
    }

    public object Trang(int mon, LocCauHoiDTO loc)
    {
        using var db = cs.TaoKetNoi();
        using var tx = db.BeginTransaction();
        var k = new PhienLamViecDAL(db, tx);
        var args = new List<object> { mon, Toi, Truong };
        string sql = Nguon;
        void Loc(string cot, object giaTri)
        {
            sql += " AND " + cot + "=@p" + args.Count;
            args.Add(giaTri);
        }
        if (!string.IsNullOrEmpty(loc.TrangThai)) Loc("q.trang_thai", loc.TrangThai);
        if (loc.Chuong > 0) Loc("q.chuong", loc.Chuong);
        if (!string.IsNullOrEmpty(loc.Loai)) Loc("q.loai", loc.Loai);
        if (!string.IsNullOrEmpty(loc.Kho)) Loc("q.do_kho", loc.Kho);
        if (!string.IsNullOrWhiteSpace(loc.Tim))
        {
            sql += " AND LOCATE(LOWER(@p" + args.Count + "),LOWER(" + Chu + "))>0";
            args.Add(loc.Tim.Trim());
        }
        int tong = Convert.ToInt32(k.GiaTri("SELECT COUNT(*)" + sql, args.ToArray()));
        int trang = Math.Min(loc.Trang, Math.Max(1, (tong + loc.Co - 1) / loc.Co));
        var cau = k.Doc("SELECT q.id,q.chuong,q.nguoi,(SELECT u.full_name FROM nguoi_dung u WHERE u.id=q.nguoi) tac_gia,q.loai,q.do_kho,q.trang_thai,q.lan,c.ten, LEFT(" + Chu + ",160) tom_tat,(SELECT COUNT(*) FROM cau_hoi h WHERE h.nguon=q.id) da_dung" + sql +
            $" ORDER BY q.id DESC LIMIT {loc.Co} OFFSET {(trang - 1) * loc.Co}", args.ToArray());
        var chuong = k.Doc("SELECT id,ten FROM chuong_mon_hoc WHERE mon=@p0 ORDER BY ten", mon);
        // Mẫu cá nhân cũ chỉ chứa mảng các dòng. Chỉ công bố mẫu chuẩn do trưởng bộ môn lưu.
        var mau = k.Doc("""
            SELECT id,ten,chi_tiet FROM ma_tran_de
            WHERE mon=@p0 AND (nguoi=@p1 OR JSON_EXTRACT(chi_tiet,'$.chuan')=true)
            ORDER BY id DESC
            """, mon, Toi);
        tx.Commit();
        return new { tong, trang, cau, chuong, mau };
    }

    public string[] Chuong(int mon)
    {
        using var db = cs.TaoKetNoi();
        return new PhienLamViecDAL(db).Doc("SELECT ten FROM chuong_mon_hoc WHERE mon=@p0 ORDER BY ten", mon).Select(x => (string)x["ten"]!).ToArray();
    }
    public bool ThemChuong(int mon, string ten)
    {
        using var db = cs.TaoKetNoi();
        return new PhienLamViecDAL(db).Ghi("INSERT IGNORE INTO chuong_mon_hoc(mon,ten) VALUES(@p0,@p1)", mon, ten.Trim()) == 1;
    }
    public bool DoiTen(int mon, int id, string ten)
    {
        using var db = cs.TaoKetNoi();
        return new PhienLamViecDAL(db).Ghi("UPDATE IGNORE chuong_mon_hoc SET ten=@p0 WHERE id=@p1 AND mon=@p2", ten.Trim(), id, mon) == 1;
    }

    public int LuuChuan(int mon, YeuCauMaTranDTO m)
    {
        using var db = cs.TaoKetNoi();
        using var tx = db.BeginTransaction();
        var k = new PhienLamViecDAL(db, tx);
        k.GiaTri("SELECT id FROM mon_hoc WHERE id=@p0 FOR UPDATE", mon);
        var chuong = k.Doc("SELECT id FROM chuong_mon_hoc WHERE mon=@p0", mon).Select(x => (int)x["id"]!).ToHashSet();
        if (m.Dong.Any(o => !chuong.Contains(o.Chuong))) throw new LoiNghiepVu("Chương không thuộc môn này.");
        if (k.GiaTri("SELECT id FROM ma_tran_de WHERE mon=@p0 AND ten=@p1 AND id<>@p2 AND JSON_EXTRACT(chi_tiet,'$.chuan')=true LIMIT 1", mon, m.Ten.Trim(), m.Id) != null)
            throw new LoiNghiepVu("Tên ma trận chuẩn đã được dùng.", 409);
        var id = m.Id;
        var json = JsonSerializer.Serialize(new { chuan = true, lan = id == 0 ? 1 : m.Lan + 1, m.Dong }, Web);
        if (id == 0)
            id = k.Them("INSERT INTO ma_tran_de(mon,nguoi,ten,chi_tiet) VALUES(@p0,@p1,@p2,@p3)", mon, Toi, m.Ten.Trim(), json);
        else if (k.Ghi("""
            UPDATE ma_tran_de SET nguoi=@p0,ten=@p1,chi_tiet=@p2
            WHERE mon=@p3 AND id=@p4 AND JSON_EXTRACT(chi_tiet,'$.chuan')=true AND JSON_EXTRACT(chi_tiet,'$.lan')=@p5
            """, Toi, m.Ten.Trim(), json, mon, id, m.Lan) != 1)
            throw new LoiNghiepVu("Ma trận đã thay đổi hoặc không thuộc môn này. Hãy tải lại.", 409);
        tx.Commit();
        return id;
    }

    public int[] Trung(int mon, string[] nd)
    {
        using var db = cs.TaoKetNoi();
        // Chỉ trả vị trí các câu trùng trong lô xem trước.
        var ten = new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < nd.Length; i++)
        {
            var key = nd[i].Trim();
            if (!ten.TryGetValue(key, out var ds)) ten[key] = ds = new();
            ds.Add(i);
        }
        var k = new PhienLamViecDAL(db);
        var list = new List<int>();
        foreach (var row in k.Doc("SELECT DISTINCT TRIM(" + Chu + ") nd" + Nguon + " AND TRIM(" + Chu + ") IN (SELECT nd FROM JSON_TABLE(@p3,'$[*]' COLUMNS(nd LONGTEXT PATH '$')) entries)", mon, Toi, Truong, JsonSerializer.Serialize(ten.Keys)))
            if (ten.TryGetValue((string)row["nd"]!, out var ds)) list.AddRange(ds);
        return list.ToArray();
    }
    public void Luu(int mon, List<DongCauHoiDTO> ds)
    {
        using var db = cs.TaoKetNoi();
        using var tx = db.BeginTransaction();
        var k = new PhienLamViecDAL(db, tx);
        k.GiaTri("SELECT id FROM mon_hoc WHERE id=@p0 FOR UPDATE", mon);
        var chuong = k.Doc("SELECT id FROM chuong_mon_hoc WHERE mon=@p0", mon).Select(x => (int)x["id"]!).ToHashSet();
        var ids = ds.Select(x => x.Cau.NoiDung.Trim()).ToArray();
        var ten = k.Doc("SELECT q.id, TRIM(" + Chu + ") nd" + Nguon + " AND TRIM(" + Chu + ") IN (SELECT nd FROM JSON_TABLE(@p3,'$[*]' COLUMNS(nd LONGTEXT PATH '$')) entries)", mon, Toi, Truong, JsonSerializer.Serialize(ids))
            .ToDictionary(x => (int)x["id"]!, x => (string)x["nd"]!);
        foreach (var d in ds)
        {
            if (!chuong.Contains(d.Chuong)) throw new LoiNghiepVu("Chương không thuộc môn này");
            if (ten.Any(x => x.Key != d.Id && string.Equals(x.Value, d.Cau.NoiDung.Trim(), StringComparison.OrdinalIgnoreCase))) throw new LoiNghiepVu("Câu hỏi trùng nội dung. Chưa lưu lô nhập.", 409);
            var cau = JsonSerializer.SerializeToNode(d.Cau, Web)!.AsObject();
            cau.Remove("score");
            var data = cau.ToJsonString(Web);
            if (data.Length > 4000000) throw new LoiNghiepVu("Câu hỏi quá lớn");
            int id = d.Id;
            if (id == 0) id = k.Them("INSERT INTO ngan_hang_cau_hoi(chuong,loai,du_lieu,nguoi) VALUES(@p0,@p1,@p2,@p3)", d.Chuong, d.Cau.KieuCauHoi, data, Toi);
            else if (k.Ghi("UPDATE ngan_hang_cau_hoi q JOIN chuong_mon_hoc c ON c.id=q.chuong SET q.chuong=@p0,q.loai=@p1,q.du_lieu=@p2,q.lan=q.lan+1,q.trang_thai='Private' WHERE q.id=@p3 AND q.nguoi=@p4 AND q.lan=@p5 AND c.mon=@p6 AND q.trang_thai='Private'", d.Chuong, d.Cau.KieuCauHoi, data, id, Toi, d.Lan, mon) != 1)
                throw new LoiNghiepVu("Câu đã thay đổi hoặc không thuộc bạn", 409);
            ten[id] = d.Cau.NoiDung.Trim();
        }
        tx.Commit();
    }
    public bool Doi(int mon, int id, string den, int lan, bool duyet)
    {
        using var db = cs.TaoKetNoi();
        var dk = duyet
            ? "q.nguoi<>@p4 AND q.trang_thai='Pending'"
            : "q.nguoi=@p4 AND q.trang_thai='Private'";
        return new PhienLamViecDAL(db).Ghi("UPDATE ngan_hang_cau_hoi q JOIN chuong_mon_hoc c ON c.id=q.chuong SET q.trang_thai=@p0,q.lan=q.lan+1 WHERE c.mon=@p1 AND q.id=@p2 AND q.lan=@p3 AND " + dk, den, mon, id, lan, Toi) == 1;
    }
    public List<Dictionary<string, object?>> UngVien(int mon)
    {
        using var db = cs.TaoKetNoi();
        return new PhienLamViecDAL(db).Doc("SELECT q.id,q.lan,q.chuong,q.do_kho,q.loai" + Nguon + " AND JSON_LENGTH(q.du_lieu, '$.options') <= 4", mon, Toi, false);
    }
    public List<YeuCauCauHoiDTO> Chon(int mon, int[] ids, Dictionary<int, int>? lan = null)
    {
        using var db = cs.TaoKetNoi();
        var k = new PhienLamViecDAL(db);
        var rows = k.Doc("SELECT q.id,q.lan,q.du_lieu" + Nguon + " AND q.id IN (SELECT id FROM JSON_TABLE(@p3,'$[*]' COLUMNS(id INT PATH '$')) entries)", mon, Toi, Truong, JsonSerializer.Serialize(ids));
        var map = rows.ToDictionary(r => (int)r["id"]!);
        if (map.Count != ids.Length || lan != null && ids.Any(id => lan[id] != Convert.ToInt32(map[id]["lan"]))) throw new LoiNghiepVu("Có câu trùng hoặc không còn khả dụng. Hãy chọn lại.", 409);
        var ds = ids.Select(id =>
        {
            var q = JsonSerializer.Deserialize<YeuCauCauHoiDTO>((string)map[id]["du_lieu"]!, Web)!;
            q.Nguon = id;
            // Kể cả câu cũ từng lưu điểm, khi chọn thủ công luôn bắt đầu từ 1 điểm.
            q.Diem = 1;
            return q;
        }).ToList();
        return ds;
    }
}
