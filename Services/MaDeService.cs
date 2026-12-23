using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Services;
using System.Text.Json;

namespace QuanLyDeThiAPI.Services;

public class MaDeService(MaDeRepository kho, DeThiRepository de, PhanQuyenService quyen)
{
    public bool ApDung(DeThi d, int ma)
    {
        var s = kho.ThuTu(d.Id, ma);
        if (s == null) return false;
        TaoDeService.ApDung(d, ma, JsonSerializer.Deserialize<ViTri[]>(s)!);
        return true;
    }
    private DeThi Tai(int id, bool chiTiet)
    {
        var d = de.LayTheoId(id, chiTiet) ?? throw new LoiNghiepVu("Không tìm thấy đề", 404);
        if (!quyen.XemMa(d, !chiTiet)) throw new LoiNghiepVu("Không có quyền xem mã đề", 403);
        return d;
    }
    public object Doc(int id, int? ma)
    {
        var d = Tai(id, ma.HasValue);
        if (!ma.HasValue) return kho.Lay(id, false);
        if (!ApDung(d, ma.Value)) throw new LoiNghiepVu("Không tìm thấy mã", 404);
        return d;
    }
    public byte[] DapAn(int id)
    {
        var d = Tai(id, true);
        var rows = kho.Lay(id, true);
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
        using var ms = new MemoryStream();
        wb.SaveAs(ms);

        return ms.ToArray();
    }
    public void Tao(int id, Tron t)
    {
        var d = Tai(id, true);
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
                s = JsonSerializer.Serialize(TaoDeService.Tron(d, t.Cau, t.Dap, t.Khoa));
            } while (!tap.Add(s));

            ds.Add(s);
        }
        kho.Ghi(d, t, ds);
    }
}
