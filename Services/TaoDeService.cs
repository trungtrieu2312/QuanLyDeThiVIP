using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;

namespace QuanLyDeThiAPI.Services;
public record OMaTran(int Chuong, int Muc, string Loai, int So, decimal Diem);
public record ViTri(int Cau, int[] DapAn);

public static class TaoDeService
{
    public static string? Loi(YeuCauCauHoi q)
    {
        if (string.IsNullOrWhiteSpace(q.NoiDung) || !NoiDungDe.HopLe(q.NoiDung)) return "Nội dung không hợp lệ";
        if (q.DoKho is not ("Easy" or "Medium" or "Hard") || q.Diem is < 0 or > 100 || decimal.Round(q.Diem, 2) != q.Diem) return "Kiểm tra độ khó và điểm";
        if (q.KieuCauHoi == "Essay") return q.CacDapAn.Count == 0 ? null : "Tự luận không có lựa chọn";
        if (q.KieuCauHoi != "MultipleChoice" || q.CacDapAn.Count is < 2 or > 6 || q.CacDapAn.Count(x => x.Dung) != 1)
            return "Cần 2–6 lựa chọn, đúng một đáp án đúng";
        if (q.CacDapAn.Any(a => string.IsNullOrWhiteSpace(a.NoiDung) || !NoiDungDe.HopLe(a.NoiDung))) return "Đáp án không hợp lệ";
        return null;
    }

    public static ViTri[] Tron(DeThi de, bool cau, bool dap, int[] khoa)
    {
        // Giữ nguyên vị trí câu tự luận, giữ liền nhóm đọc chung. Chỉ hoán đổi trong từng phần.
        var ds = de.CacCauHoi;
        var kq = ds.Select((q, i) => new ViTri(i, Enumerable.Range(0, q.CacDapAn.Count).ToArray())).ToArray();
        for (int i = 0; i < ds.Count; i++)
        {
            var q = ds[i];
            if (dap && !khoa.Contains(i + 1) && !q.KhoaTron && !System.Text.RegularExpressions.Regex.IsMatch(
                string.Join(" ", q.CacDapAn.Select(a => a.NoiDung)), @"(?i)tất cả|cả [A-F]|phương án trên|[A-F] và [A-F]"))
                Random.Shared.Shuffle(kq[i].DapAn);
        }
        if (!cau) return kq;
        var ketQua = new List<ViTri>();
        var khoi = new List<ViTri[]>();
        void Ghep()
        {
            var mang = khoi.ToArray();
            Random.Shared.Shuffle(mang);
            foreach (var day in mang) ketQua.AddRange(day);
            khoi.Clear();
        }
        for (int dau = 0; dau < ds.Count;)
        {
            int cuoi = dau + 1;
            while (cuoi < ds.Count && ds[dau].Nhom != 0 && ds[cuoi].Nhom == ds[dau].Nhom) cuoi++;
            var day = kq[dau..cuoi];
            // Câu khóa hoặc tự luận cố định cả khối để không tách đoạn dẫn khỏi nhóm.
            if (day.Any(x => khoa.Contains(x.Cau + 1) || ds[x.Cau].KieuCauHoi == "Essay"))
            {
                Ghep(); ketQua.AddRange(day);
            }
            else
            {
                if (ds[dau].TronNhom) Random.Shared.Shuffle(day);
                khoi.Add(day);
            }
            dau = cuoi;
        }
        Ghep();
        return ketQua.ToArray();
    }

    public static void ApDung(DeThi de, int ma, ViTri[] map)
    {
        de.Ma += "-" + ma;
        de.TieuDe += " · Mã " + ma;
        de.CacCauHoi = map.Select((v, i) =>
        {
            var q = de.CacCauHoi[v.Cau];
            q.ThuTu = i + 1;
            q.CacDapAn = v.DapAn.Select((j, n) =>
            {
                var a = q.CacDapAn[j];
                a.Nhan = ((char)('A' + n)).ToString();
                return a;
            }).ToList();
            return q;
        }).ToList();
    }
}
