using System.Text.Json;

namespace QuanLyDeThiVIP.BLL;

public class TronDeBLL(MaDeDAL maDeDAL, DeThiDAL deThiDAL, PhanQuyenBLL phanQuyenBLL)
{
    public bool ApDung(DeThiDTO d, int ma)
    {
        var s = maDeDAL.ThuTu(d.Id, ma);
        if (s == null) return false;
        TaoDeBLL.ApDung(d, ma, JsonSerializer.Deserialize<ViTri[]>(s)!);
        return true;
    }
    private DeThiDTO Tai(int id, bool chiTiet)
    {
        var d = deThiDAL.LayTheoId(id, chiTiet) ?? throw new LoiNghiepVu("Không tìm thấy đề", 404);
        if (!phanQuyenBLL.XemMa(d, !chiTiet)) throw new LoiNghiepVu("Không có quyền xem mã đề", 403);
        return d;
    }
    public object Doc(int id, int? ma)
    {
        var d = Tai(id, ma.HasValue);
        if (!ma.HasValue) return maDeDAL.Lay(id, false);
        if (!ApDung(d, ma.Value)) throw new LoiNghiepVu("Không tìm thấy mã", 404);
        return d;
    }
    public byte[] DapAn(int id)
    {
        var d = Tai(id, true);
        var rows = maDeDAL.Lay(id, true);
        if (rows.Count == 0) throw new LoiNghiepVu("Chưa có mã", 404);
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
        // Câu tự luận giữ nguyên vị trí ở mọi mã.
        var tuLuan = d.CacCauHoi.Where(q => q.KieuCauHoi == LoaiCauHoi.TuLuan).ToList();
        if (tuLuan.Count > 0)
        {
            var hd = wb.AddWorksheet("Hướng dẫn chấm");
            hd.Cell("A1").Value = "Câu";
            hd.Cell("B1").Value = "Điểm";
            hd.Cell("C1").Value = "Đáp án và hướng dẫn chấm tự luận";
            hd.Row(1).Style.Font.Bold = true;
            hd.Column(3).Width = 85;
            hd.SheetView.FreezeRows(1);
            int r = 2;
            foreach (var q in tuLuan)
            {
                hd.Cell(r, 1).Value = q.ThuTu;
                hd.Cell(r, 2).Value = q.Diem;
                hd.Cell(r, 3).Value = q.HuongDanCham ?? "Chưa có hướng dẫn chấm";
                hd.Cell(r, 3).Style.Alignment.WrapText = true;
                r++;
            }
        }
        using var ms = new MemoryStream();
        wb.SaveAs(ms);

        return ms.ToArray();
    }
    public void Tao(int id, YeuCauTronDeDTO t)
    {
        var d = Tai(id, true);
        if (d.CacCauHoi.Any(q => !string.IsNullOrEmpty(q.DoanChung)))
            throw new LoiNghiepVu("Hãy mở và lưu lại đề để đưa đoạn dẫn cũ vào từng câu trước khi trộn.");
        if (d.BanPdf != 0 || !QuyTrinhDeThi.CoTheGiaoVienSua(d.TrangThai) || t.So is < 1 or > 50 || t.Dau is < 1 or > 9999 || (!t.Cau && !t.Dap)
           || QuyTrinhDeThi.KiemTraNoiDung(d).Count != 0 || t.Khoa.Any(x => x < 1 || x > d.CacCauHoi.Count))
            throw new LoiNghiepVu("Kiểm tra đề, số mã, câu khóa và tổng điểm.");

        var ds = new List<string>();
        var tap = new HashSet<string>();
        for (int i = 0; i < t.So; i++)
        {
            string s;
            int lan = 0;
            do
            {
                if (++lan > 100) throw new LoiNghiepVu("Không đủ hoán vị khác nhau. Giảm số mã hoặc mở khóa thêm câu.");
                s = JsonSerializer.Serialize(TaoDeBLL.Tron(d, t.Cau, t.Dap, t.Khoa));
            } while (!tap.Add(s));

            ds.Add(s);
        }
        maDeDAL.Ghi(d, t, ds);
    }
}
