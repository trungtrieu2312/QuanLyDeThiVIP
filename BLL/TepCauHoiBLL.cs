using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System.IO.Compression;
using System.Text.RegularExpressions;

namespace QuanLyDeThiVIP.BLL;
public static class TepCauHoiBLL
{
    static readonly string[] Cot = ["Nội dung", "Loại", "A", "B", "C", "D", "E", "F", "Đúng", "Độ khó", "Điểm", "Chương", "Mức", "Khóa trộn"];
    static readonly string[] Mau = ["2 + 3 = ?", "TN", "3", "4", "5", "6", "", "", "C", "Dễ", "1", "", "1", "Không"];
    public const string Excel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    public static byte[] Tao(bool word, string[] chuong)
    {
        using var ms = new MemoryStream();
        if (word)
        {
            using var doc = WordprocessingDocument.Create(ms, DocumentFormat.OpenXml.WordprocessingDocumentType.Document);
            var part = doc.AddMainDocumentPart();
            var body = new Body();
            foreach (string s in new[] { "Câu 1. 2 + 3 = ?", "A. 3", "B. 4", "*C. 5", "D. 6", "Độ khó: Dễ", "Điểm: 1", "Mức: 1", "Chương: " + chuong.FirstOrDefault(), "Câu 2. Giải thích kết quả.", "Loại: TL", "Điểm: 2" })
                body.Append(new Paragraph(new Run(new Text(s))));
            part.Document = new Document(body);
            doc.Dispose();
        }
        else
        {
            using var wb = new XLWorkbook();
            var hd = wb.AddWorksheet("Hướng dẫn");
            hd.Cell(1, 1).Value = "Mỗi dòng một câu. TN cần 2–6 lựa chọn liên tiếp và một chữ cái đúng. TL bỏ trống A–F và Đúng.";
            hd.Cell(2, 1).Value = "Mức 1–4: Nhận biết, Thông hiểu, Vận dụng, Vận dụng cao. Chương trống dùng chương trên màn hình. Thay dòng mẫu.";
            hd.Column(1).Width = 120;
            var s = wb.AddWorksheet("Câu hỏi");
            var dm = wb.AddWorksheet("Danh mục");
            for (int i = 0; i < chuong.Length; i++) dm.Cell(i + 1, 1).Value = chuong[i];
            for (int i = 0; i < Cot.Length; i++)
            {
                s.Cell(1, i + 1).Value = Cot[i]; s.Cell(2, i + 1).Value = Mau[i];
            }
            s.Columns(1, 14).Width = 15; s.Column(1).Width = 52;
            s.Row(1).Style.Font.Bold = true; s.SheetView.FreezeRows(1);
            foreach (var (col, list) in new[] { ("B", "TN,TL"), ("I", "A,B,C,D,E,F"), ("J", "Dễ,Trung bình,Khó"), ("M", "1,2,3,4"), ("N", "Có,Không") })
                s.Range(col + "2:" + col + "1001").CreateDataValidation().List("\"" + list + "\"");
            if (chuong.Length > 0) s.Range("L2:L1001").CreateDataValidation().List(dm.Range(1, 1, chuong.Length, 1));
            wb.SaveAs(ms);
        }
        return ms.ToArray();
    }

    static IEnumerable<string[]> Word(Stream stream)
    {
        using var doc = WordprocessingDocument.Open(stream, false);
        var body = doc.MainDocumentPart!.Document!.Body!;
        if (body.Descendants().Any(x => x.LocalName is "drawing" or "pict" or "oMath" or "tbl" or "object"))
            throw new InvalidDataException("Hãy chuyển bảng, ảnh và phương trình Word sang văn bản hoặc nhập riêng trong trình soạn đề.");
        string[]? r = null;
        foreach (var p in body.Elements<Paragraph>())
        {
            var line = p.InnerText.Trim();
            if (line == "") continue;
            var m = Regex.Match(line, @"^Câu\s+\d+\s*[.:)]\s*(.*)$", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                if (r != null) yield return r;
                r = Enumerable.Repeat("", 14).ToArray(); r[0] = m.Groups[1].Value; r[1] = "TN"; continue;
            }
            if (r == null) throw new InvalidDataException("Mỗi câu bắt đầu bằng Câu 1. …");
            m = Regex.Match(line, @"^(\*?)\s*([A-F])[.)]\s*(.+)$");
            if (m.Success)
            {
                var key = m.Groups[2].Value;
                int pos = 2 + key[0] - 'A';
                if (r[pos] != "") throw new InvalidDataException("Nhãn đáp án trùng: " + key);
                r[pos] = m.Groups[3].Value;
                if (m.Groups[1].Value == "*") r[8] += key;
                continue;
            }
            var t = line.Split(':', 2);
            int j = t[0].Trim().ToLowerInvariant() switch { "loại" => 1, "đáp án" => 8, "độ khó" => 9, "điểm" => 10, "chương" => 11, "mức" => 12, "khóa trộn" => 13, _ => -1 };
            if (t.Length != 2 || j < 0) throw new InvalidDataException("Không nhận diện được đoạn: " + line[..Math.Min(60, line.Length)]);
            if (j == 1) r[j] = t[1].Trim();
            else r[j] += t[1].Trim();
        }
        if (r != null) yield return r;
    }
    static IEnumerable<string[]> Bang(Stream stream)
    {
        using var wb = new XLWorkbook(stream);
        var s = wb.Worksheet("Câu hỏi");
        if (!Cot.SequenceEqual(Cot.Select((_, i) => s.Cell(1, i + 1).GetString().Trim()))) throw new InvalidDataException("Sai tiêu đề. Dùng mẫu Excel của hệ thống.");
        foreach (var row in s.RowsUsed().Skip(1))
        {
            if (row.CellsUsed().Any(x => x.HasFormula)) throw new InvalidDataException("Chỉ nhập giá trị, không dùng công thức Excel.");
            yield return Cot.Select((_, i) => row.Cell(i + 1).GetString().Trim()).ToArray();
        }
    }

    public static DongNhapDTO[] Doc(TepNhapDTO file)
    {
        using var stream = file.OpenReadStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Read, true))
            if (zip.Entries.Count > 1500 || zip.Entries.Sum(x => x.Length) > 32000000) throw new InvalidDataException("Tệp giải nén quá lớn");
        stream.Position = 0;
        var rows = Path.GetExtension(file.FileName).ToLowerInvariant() switch
        {
            ".docx" => Word(stream),
            ".xlsx" => Bang(stream),
            _ => throw new InvalidDataException("Chọn .docx hoặc .xlsx")
        };
        var ds = new List<DongNhapDTO>();
        foreach (var r in rows)
        {
            if (ds.Count >= 1000) throw new InvalidDataException("Tối đa 1.000 câu mỗi lần");
            var q = new YeuCauCauHoiDTO
            {
                NoiDung = r[0],
                KieuCauHoi = r[1].ToUpperInvariant() switch { "TN" or "TRẮC NGHIỆM" => "MultipleChoice", "TL" or "TỰ LUẬN" => "Essay", _ => "" },
                DoKho = r[9].ToLowerInvariant() switch { "dễ" => "Easy", "" or "vừa" or "trung bình" => "Medium", "khó" => "Hard", _ => "" },
                KhoaTron = r[13].Equals("Có", StringComparison.OrdinalIgnoreCase)
            };
            if (r[10] != "") q.Diem = decimal.TryParse(r[10].Replace(',', '.'), System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : -1;
            int muc = r[12] == "" ? 1 : int.TryParse(r[12], out var n) ? n : 0;
            string? loi = null;
            for (int i = 0; i < 6; i++) if (r[i + 2] != "")
                {
                    if (q.CacDapAn.Count != i) loi = "Thiếu lựa chọn ở giữa";
                    q.CacDapAn.Add(new() { NoiDung = r[i + 2], Dung = r[8].ToUpperInvariant() == ((char)('A' + i)).ToString() });
                }
            if (muc is < 1 or > 4 || (q.KieuCauHoi == "Essay" && r[8] != "")) loi = "Sai mức hoặc tự luận có đáp án trắc nghiệm";
            ds.Add(new DongNhapDTO(q, muc, r[11], loi ?? TaoDeBLL.Loi(q)));
        }
        if (ds.Count == 0) throw new InvalidDataException("Không có câu hỏi");
        return ds.ToArray();
    }
}
