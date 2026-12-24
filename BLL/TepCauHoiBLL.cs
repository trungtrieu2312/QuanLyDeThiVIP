using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System.IO.Compression;
using System.Text.RegularExpressions;

namespace QuanLyDeThiVIP.BLL;
public static class TepCauHoiBLL
{
    static readonly string[] Cot = ["Nội dung", "Loại", "A", "B", "C", "D", "E", "F", "Đúng", "Độ khó", "Điểm", "Chương", "Mức", "Khóa trộn"];
    public const string Excel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    public static byte[] Tao(bool word, string[] chuong)
    {
        using var ms = new MemoryStream();
        if (word) TaoWord(ms);
        else TaoExcel(ms, chuong);
        return ms.ToArray();
    }

    const string TracNghiem = "Một ô rừng rộng 0,5 ha có 300 cây. Mật độ cây trong ô là bao nhiêu?";
    const string TuLuan = "Giải thích hai cách lớp lá rụng giúp hạn chế xói mòn đất rừng.";
    static readonly string[] LuaChon = ["150 cây/ha", "300 cây/ha", "600 cây/ha", "900 cây/ha"];

    static void TaoWord(Stream ms)
    {
        using var doc = WordprocessingDocument.Create(ms, DocumentFormat.OpenXml.WordprocessingDocumentType.Document);
        var part = doc.AddMainDocumentPart();
        Paragraph Dong(string text, string mau = "263D55", int co = 23, bool dam = false, int truoc = 0)
        {
            var font = new RunProperties(new RunFonts { Ascii = "Arial", HighAnsi = "Arial" });
            if (dam) font.Append(new Bold());
            font.Append(new Color { Val = mau }, new FontSize { Val = co.ToString() });
            return new Paragraph(new ParagraphProperties(new SpacingBetweenLines
                { Before = truoc.ToString(), After = "90", Line = "300", LineRule = LineSpacingRuleValues.Auto }),
                new Run(font, new Text(text)));
        }

        // Đặt hướng dẫn ở đầu trang để trình nhập chỉ đọc các câu hỏi trong thân văn bản.
        var hd = part.AddNewPart<HeaderPart>();
        hd.Header = new Header(
            Dong("Mẫu nhập câu hỏi", "183B69", 34, true),
            Dong("Thay hai ví dụ dưới đây bằng câu hỏi của bạn. Mỗi dòng là một đoạn, xuống dòng bằng Enter.", "395675", 20),
            Dong("TN   Dùng 2–6 lựa chọn liên tiếp từ A đến F. Đặt dấu * trước một đáp án đúng, ví dụ *C.", "176A59", 20),
            Dong("TL    Bỏ các dòng lựa chọn. Ghi độ khó Dễ, Trung bình hoặc Khó và điểm cho mỗi câu.", "395675", 20),
            Dong("Mức 1–4 tương ứng nhận biết, thông hiểu, vận dụng và vận dụng cao. Để trống chương để dùng chương đã chọn khi nhập vào ngân hàng.", "395675", 20));
        var body = new Body(Dong("Câu 1. " + TracNghiem, "183B69", 24, true, 260), Dong("Loại: TN", "235CAE", 21, true));
        for (int i = 0; i < LuaChon.Length; i++)
            body.Append(Dong($"{(i == 2 ? "*" : "")}{(char)('A' + i)}. {LuaChon[i]}"));
        body.Append(Dong("Độ khó: Dễ"), Dong("Điểm: 0,5"), Dong("Mức: 1"), Dong("Chương:"), Dong("Khóa trộn: Không"),
            Dong("Câu 2. " + TuLuan, "183B69", 24, true, 320),
            Dong("Loại: TL", "235CAE", 21, true), Dong("Độ khó: Trung bình"), Dong("Điểm: 2"), Dong("Mức: 2"), Dong("Chương:"), Dong("Khóa trộn: Không"),
            new SectionProperties(
                new HeaderReference { Type = HeaderFooterValues.Default, Id = part.GetIdOfPart(hd) },
                new PageSize { Width = 11906U, Height = 16838U },
                new PageMargin { Top = 3950, Bottom = 1200, Left = 1200U, Right = 1200U, Header = 580U, Footer = 580U, Gutter = 0U }));
        part.Document = new Document(body);
    }

    static void TaoExcel(Stream ms, string[] chuong)
    {
        using var wb = new XLWorkbook();
        var s = wb.AddWorksheet("Câu hỏi");
        var hd = wb.AddWorksheet("Hướng dẫn");
        var xanh = XLColor.FromHtml("#173B67");
        var luc = XLColor.FromHtml("#08775F");
        s.TabColor = luc;
        hd.TabColor = xanh;
        s.SheetView.Freeze(1, 1);
        s.Columns(1, 14).Width = 14;
        s.Column(1).Width = 48;
        s.Column(2).Width = 9;
        s.Columns(3, 8).Width = 17;
        s.Column(9).Width = 9;
        s.Column(11).Width = 10;
        for (int i = 0; i < Cot.Length; i++) s.Cell(1, i + 1).Value = Cot[i];
        var dau = s.Range("A1:N1").Style;
        dau.Font.Bold = true;
        dau.Font.FontColor = XLColor.White;
        dau.Fill.BackgroundColor = xanh;
        dau.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        dau.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        s.Range("C1:H1").Style.Fill.BackgroundColor = luc;
        s.Row(1).Height = 30;
        s.Cell("A2").Value = TracNghiem;
        s.Cell("B2").Value = "TN";
        for (int i = 0; i < LuaChon.Length; i++) s.Cell(2, i + 3).Value = LuaChon[i];
        s.Cell("I2").Value = "C";
        s.Cell("J2").Value = "Dễ";
        s.Cell("K2").Value = 0.5;
        s.Cell("A3").Value = TuLuan;
        s.Cell("B3").Value = "TL";
        s.Cell("J3").Value = "Trung bình";
        s.Cell("K3").Value = 2;
        s.Rows(2, 3).Height = 56;
        s.Range("A2:N3").Style.Alignment.WrapText = true;
        s.Range("A2:N3").Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        s.Range("A2:N2").Style.Fill.BackgroundColor = XLColor.FromHtml("#E6F5EF");
        s.Range("A3:N3").Style.Fill.BackgroundColor = XLColor.FromHtml("#EDF4FF");
        s.Range("B2:N3").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        foreach (var (col, list) in new[] { ("B", "TN,TL"), ("I", "A,B,C,D,E,F"), ("J", "Dễ,Trung bình,Khó"), ("M", "1,2,3,4"), ("N", "Có,Không") })
            s.Range(col + "2:" + col + "1001").CreateDataValidation().List("\"" + list + "\"");

        s.Column(12).Width = 32;
        s.Cell("M2").Value = 1;
        s.Cell("M3").Value = 2;
        s.Cell("N2").Value = s.Cell("N3").Value = "Không";
        if (chuong.Length > 0)
        {
            var dm = wb.AddWorksheet("Danh mục");
            dm.Column(1).Width = 56;
            for (int i = 0; i < chuong.Length; i++) dm.Cell(i + 1, 1).Value = chuong[i];
            s.Range("L2:L1001").CreateDataValidation().List(dm.Range(1, 1, chuong.Length, 1));
        }
        hd.ShowGridLines = false;
        hd.Column(1).Width = 24;
        hd.Column(2).Width = 86;
        hd.Range("A1:B1").Merge();
        hd.Cell("A1").Value = "   Hướng dẫn nhập câu hỏi";
        hd.Row(1).Height = 42;
        hd.Range("A1:B1").Style.Fill.BackgroundColor = xanh;
        hd.Cell("A1").Style.Font.SetBold().Font.SetFontSize(16).Font.SetFontColor(XLColor.White);
        hd.Range("A1:B11").Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        var buoc = new[] {
            ("Bắt đầu", "Trong trang Câu hỏi, thay hoặc xóa hai dòng ví dụ. Giữ nguyên tên trang và hàng tiêu đề. Mỗi dòng là một câu."),
            ("A   Nội dung", "Nhập văn bản, không cần đánh số. Thêm ảnh hoặc công thức sau khi nhập vào trình soạn đề."),
            ("B   Loại", "Chọn TN cho trắc nghiệm hoặc TL cho tự luận."),
            ("C–H   Lựa chọn", "Với TN, nhập 2–6 lựa chọn liên tiếp từ A đến F. Với TL, để trống cả phần lựa chọn và cột Đúng."),
            ("I   Đúng", "Chọn một chữ cái tương ứng với đáp án đúng, ví dụ C cho lựa chọn thứ ba."),
            ("J–K   Độ khó và điểm", "Chọn Dễ, Trung bình hoặc Khó. Nhập điểm bằng số, tối đa hai chữ số thập phân. Không dùng công thức Excel."),
            ("L   Chương", "Khi nhập vào ngân hàng, chọn tên chương của môn hoặc để trống để dùng chương mặc định. Khi nhập thẳng vào đề, có thể bỏ trống."),
            ("M   Mức", "1 = Nhận biết, 2 = Thông hiểu, 3 = Vận dụng, 4 = Vận dụng cao. Dùng để tạo ma trận trong ngân hàng."),
            ("N   Khóa trộn", "Chọn Có để giữ vị trí câu khi trộn mã đề. Chọn Không để cho phép đổi vị trí."),
            ("Kiểm tra", "Lưu dạng .xlsx, tối đa 1.000 câu và 8 MB. Chọn tệp trên trang soạn đề, bấm Kiểm tra tệp rồi chọn câu cần thêm.")
        };
        int r = 2;
        foreach (var (ten, noiDung) in buoc)
        {
            hd.Row(r).Height = 48;
            hd.Range(r, 1, r, 2).Style.Fill.BackgroundColor = XLColor.FromHtml(r % 2 == 0 ? "#EAF4FA" : "#F6FAFD");
            hd.Cell(r, 1).Value = ten;
            hd.Cell(r, 1).Style.Font.SetBold().Font.SetFontColor(luc);
            hd.Cell(r, 2).Value = noiDung;
            hd.Range(r, 1, r, 2).Style.Alignment.WrapText = true;
            r++;
        }
        wb.SaveAs(ms);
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
        if (file.Length > 8_000_000) throw new InvalidDataException("Tệp vượt quá 8 MB.");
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
