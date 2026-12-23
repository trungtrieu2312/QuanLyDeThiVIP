using MySql.Data.MySqlClient;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using System.Text.Json;

namespace QuanLyDeThiAPI.Repositories;

public partial class DeThiRepository
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    public YeuCauDeThi? BanCu(int id, int so)
    {
        using var db = _csdl.TaoKetNoi();
        var data = new KhoLamViec(db).GiaTri("SELECT noi_dung FROM phien_ban_de_thi WHERE de_id=@p0 AND so=@p1", id, so);
        return data is string s ? JsonSerializer.Deserialize<YeuCauDeThi>(s, Web) : null;
    }

    private static void LuuMoc(MySqlConnection db, MySqlTransaction tx, DeThi de, int? tuBan = null)
    {
        var kho = new KhoLamViec(db, tx);
        var json = JsonSerializer.Serialize(new
        {
            title = de.TieuDe,
            subjectId = de.MaMonHoc,
            examPeriodId = de.MaDotThi,
            examType = de.KieuDe,
            durationMinutes = de.SoPhut,
            totalScore = de.TongDiem,
            notes = de.GhiChu,
            questions = de.CacCauHoi
        }, Web);
        var cu = kho.Doc("SELECT so,noi_dung FROM phien_ban_de_thi WHERE de_id=@p0 ORDER BY so DESC LIMIT 1", de.Id).FirstOrDefault();
        if (tuBan == null && cu?["noi_dung"] as string == json) return;
        kho.Ghi("INSERT INTO phien_ban_de_thi(de_id,so,noi_dung,tu_ban) VALUES(@p0,@p1,@p2,@p3)",
            de.Id, Convert.ToInt32(cu?["so"]) + 1, json, tuBan);
    }

    private static void ThemCauHoi(MySqlConnection db, MySqlTransaction tx, int id, List<CauHoi> ds, List<CauHoi>? truoc = null)
    {
        var kho = new KhoLamViec(db, tx);
        var cu = (truoc ?? []).ToDictionary(q => q.Id);
        // Chỉ dời các hàng đổi vị trí hoặc bị xóa để giải phóng khóa duy nhất.
        var dungCho = ds.Select((q, i) => (q.Id, ViTri: i + 1)).Where(x => cu.TryGetValue(x.Id, out var q) && q.ThuTu == x.ViTri).Select(x => x.Id).ToHashSet();
        foreach (var key in cu.Keys.Where(k => !dungCho.Contains(k)))
            kho.Ghi("UPDATE cau_hoi SET order_no=-order_no WHERE id=@p0", key);
        int stt = 0;
        foreach (var q in ds)
        {
            ++stt;
            var args = new object?[] { id, stt, q.NoiDung, q.KieuCauHoi, q.DoKho, q.Diem, q.Nguon, q.KhoaTron, q.Nhom, q.Id, q.DoanChung, q.TronNhom };
            if (cu.Remove(q.Id, out var old))
            {
                if (old.ThuTu != stt || old.NoiDung != q.NoiDung || old.KieuCauHoi != q.KieuCauHoi || old.DoKho != q.DoKho || old.Diem != q.Diem || old.Nguon != q.Nguon || old.KhoaTron != q.KhoaTron || old.Nhom != q.Nhom || old.DoanChung != q.DoanChung || old.TronNhom != q.TronNhom)
                    kho.Ghi("UPDATE cau_hoi SET order_no=@p1,content=@p2,question_type=@p3,difficulty=@p4,score=@p5,nguon=@p6,khoa_tron=@p7,nhom=@p8,doan_chung=@p10,tron_nhom=@p11 WHERE id=@p9 AND exam_id=@p0", args);
            }
            else
                q.Id = kho.Them("INSERT INTO cau_hoi(exam_id,order_no,content,question_type,difficulty,score,nguon,khoa_tron,nhom,doan_chung,tron_nhom) VALUES(@p0,@p1,@p2,@p3,@p4,@p5,@p6,@p7,@p8,@p10,@p11)", args);
            var da = old?.CacDapAn.ToDictionary(a => a.Id) ?? new();
            // Nhãn bị ràng buộc A–F. Chỉ tháo dòng đổi vị trí, giữ lại ID khi gắn nhãn mới.
            foreach (var a in da.Values)
            {
                int pos = q.CacDapAn.FindIndex(x => x.Id == a.Id);
                if (pos < 0 || a.Nhan != ((char)('A' + pos)).ToString())
                    kho.Ghi("DELETE FROM dap_an WHERE id=@p0 AND question_id=@p1", a.Id, q.Id);
            }
            int i = 0;
            foreach (var a in q.CacDapAn)
            {
                string nhan = ((char)('A' + i++)).ToString();
                da.Remove(a.Id, out var prior);
                if (prior?.Nhan == nhan)
                {
                    if (prior.NoiDung != a.NoiDung || prior.Dung != a.Dung)
                        kho.Ghi("UPDATE dap_an SET content=@p0,is_correct=@p1 WHERE id=@p2", a.NoiDung, a.Dung, a.Id);
                }
                else kho.Ghi("INSERT INTO dap_an(id,question_id,label,content,is_correct) VALUES(@p0,@p1,@p2,@p3,@p4)", prior?.Id, q.Id, nhan, a.NoiDung, a.Dung);
            }
        }
        foreach (int key in cu.Keys) kho.Ghi("DELETE FROM cau_hoi WHERE id=@p0", key);
    }
}
