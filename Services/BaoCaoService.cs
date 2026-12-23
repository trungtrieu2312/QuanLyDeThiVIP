using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;
using QuanLyDeThiAPI.Services;
using System.Text.Json;

namespace QuanLyDeThiAPI.Services;

public class BaoCaoService(BaoCaoRepository kho, PhanQuyenService quyen)
{
    public object Loc() => kho.Loc();
    public void Giao(Giao g)
    {
        if (g.So is < 1 or > 100 || g.Han.Year < 2000 || !kho.PhanCong(g)) throw new LoiNghiepVu("Kiểm tra số đề, hạn nộp, giáo viên và đợt thi đang mở.");
    }
    public Dictionary<string, List<Dictionary<string, object?>>> Lay(int mon, int dot, int gv, int bm, int khoa) => kho.BaoCao(mon, dot, gv, bm, khoa);
    public byte[] Excel(Dictionary<string, List<Dictionary<string, object?>>> data)
    {
        using var wb = new XLWorkbook();
        foreach (var (ten, rows) in data)
        {
            var s = wb.AddWorksheet(ten);
            s.Cell(1, 1).Value = ten + " · " + DateTime.Now.ToString("dd/MM/yyyy HH:mm") + " · Người xuất #" + quyen.Toi;
            if (rows.Count == 0) { s.Cell(3, 1).Value = "Không có dữ liệu"; continue; }
            int i = 2;
            foreach (var row in rows)
            {
                int j = 1;
                foreach (var (key, value) in row)
                {
                    if (i == 2) s.Cell(2, j).Value = key;
                    var cell = s.Cell(i + 1, j++);
                    if (value is DateTime time) cell.Value = time;
                    else if (value is int or long or ulong) cell.Value = Convert.ToDouble(value);
                    else cell.Value = value?.ToString() ?? "";
                }
                i++;
            }
            s.Row(2).Style.Font.Bold = true;
            s.Row(2).Style.Fill.BackgroundColor = XLColor.LightBlue;
            s.Range(2, 1, i, rows[0].Count).SetAutoFilter();
            s.Columns(1, rows[0].Count).Width = 24;
            s.SheetView.FreezeRows(2);
        }
        using var ms = new MemoryStream();
        wb.SaveAs(ms);

        return ms.ToArray();
    }
}
