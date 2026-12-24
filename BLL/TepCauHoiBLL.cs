using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System.IO.Compression;
using System.Text.RegularExpressions;

namespace QuanLyDeThiVIP.BLL;
public static class TepCauHoiBLL
{
    static readonly string[] Cot = ["Nội dung", "Loại", "A", "B", "C", "D", "Đúng", "Độ khó", "Điểm", "Khóa trộn", "Hướng dẫn chấm"];
    public const string Excel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    public static byte[] Tao(bool word)
    {
        using var ms = new MemoryStream();
        if (word) TaoWord(ms);
        else TaoExcel(ms);
        return ms.ToArray();
    }

    const string TracNghiem = "Một ô rừng rộng 0,5 ha có 300 cây. Mật độ cây trong ô là bao nhiêu?";
    const string Cham = "Giảm lực va đập của hạt mưa (1 điểm). Làm chậm dòng chảy mặt, hạn chế cuốn trôi đất (1 điểm).";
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
            Dong("TN   Dùng 2–4 lựa chọn liên tiếp từ A đến D. Đặt dấu * trước một đáp án đúng, ví dụ *C.", "176A59", 20),
            Dong("TL    Ghi từng ý và số điểm sau nhãn Hướng dẫn chấm. Không nhập lựa chọn A–D.", "395675", 20),
            Dong("Ghi điểm cho từng câu, ví dụ 0,5 hoặc 2. Chọn Có ở Khóa trộn để giữ thứ tự các đáp án.", "395675", 20));
        var body = new Body(Dong("Câu 1. " + TracNghiem, "183B69", 24, true, 260), Dong("Loại: TN", "235CAE", 21, true));
        for (int i = 0; i < LuaChon.Length; i++)
            body.Append(Dong($"{(i == 2 ? "*" : "")}{(char)('A' + i)}. {LuaChon[i]}"));
        body.Append(Dong("Độ khó: Dễ"));
        body.Append(Dong("Điểm: 0,5"));
        body.Append(Dong("Khóa trộn: Không"),
            Dong("Câu 2. " + TuLuan, "183B69", 24, true, 320),
            Dong("Loại: TL", "235CAE", 21, true), Dong("Độ khó: Trung bình"));
        body.Append(Dong("Điểm: 2"), Dong("Hướng dẫn chấm: " + Cham, "176A59", 21));
        body.Append(Dong("Khóa trộn: Không"),
            new SectionProperties(
                new HeaderReference { Type = HeaderFooterValues.Default, Id = part.GetIdOfPart(hd) },
                new PageSize { Width = 11906U, Height = 16838U },
                new PageMargin { Top = 3950, Bottom = 1200, Left = 1200U, Right = 1200U, Header = 580U, Footer = 580U, Gutter = 0U }));
        part.Document = new Document(body);
    }

    static void TaoExcel(Stream ms)
    {
        using var wb = new XLWorkbook();
        var s = wb.AddWorksheet("Câu hỏi");
        var hd = wb.AddWorksheet("Hướng dẫn");
        var xanh = XLColor.FromHtml("#173B67");
        var luc = XLColor.FromHtml("#08775F");
        s.TabColor = luc;
        hd.TabColor = xanh;
        s.SheetView.Freeze(1, 1);
        int cuoi = Cot.Length;
        s.Columns(1, cuoi).Width = 14;
        s.Column(1).Width = 48;
        s.Column(2).Width = 9;
        s.Columns(3, 6).Width = 17;
        s.Column(7).Width = 9;
        s.Column(9).Width = 10;
        s.Column(11).Width = 50;
        s.Cell("K3").Value = Cham;
        for (int i = 0; i < cuoi; i++) s.Cell(1, i + 1).Value = Cot[i];
        var dau = s.Range(1, 1, 1, cuoi).Style;
        dau.Font.Bold = true;
        dau.Font.FontColor = XLColor.White;
        dau.Fill.BackgroundColor = xanh;
        dau.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        dau.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        s.Range("C1:F1").Style.Fill.BackgroundColor = luc;
        s.Row(1).Height = 30;
        s.Cell("A2").Value = TracNghiem;
        s.Cell("B2").Value = "TN";
        for (int i = 0; i < LuaChon.Length; i++) s.Cell(2, i + 3).Value = LuaChon[i];
        s.Cell("G2").Value = "C";
        s.Cell("H2").Value = "Dễ";
        s.Cell("I2").Value = 0.5;
        s.Cell("A3").Value = TuLuan;
        s.Cell("B3").Value = "TL";
        s.Cell("H3").Value = "Trung bình";
        s.Cell("I3").Value = 2;
        s.Rows(2, 3).Height = 56;
        s.Range(2, 1, 3, cuoi).Style.Alignment.WrapText = true;
        s.Range(2, 1, 3, cuoi).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        s.Range(2, 1, 2, cuoi).Style.Fill.BackgroundColor = XLColor.FromHtml("#E6F5EF");
        s.Range(3, 1, 3, cuoi).Style.Fill.BackgroundColor = XLColor.FromHtml("#EDF4FF");
        s.Range(2, 2, 3, cuoi).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        foreach (var (col, list) in new[] { ("B", "TN,TL"), ("G", "A,B,C,D"), ("H", "Dễ,Trung bình,Khó"), ("J", "Có,Không") })
            s.Range(col + "2:" + col + "1001").CreateDataValidation().List("\"" + list + "\"");

        s.Cell("J2").Value = s.Cell("J3").Value = "Không";
        s.Cell("K3").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        hd.ShowGridLines = false;
        hd.Column(1).Width = 24;
        hd.Column(2).Width = 86;
        hd.Range("A1:B1").Merge();
        hd.Cell("A1").Value = "   Hướng dẫn nhập câu hỏi";
        hd.Row(1).Height = 42;
        hd.Range("A1:B1").Style.Fill.BackgroundColor = xanh;
        hd.Cell("A1").Style.Font.SetBold().Font.SetFontSize(16).Font.SetFontColor(XLColor.White);
        hd.Range("A1:B9").Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        var buoc = new[] {
            ("Bắt đầu", "Trong trang Câu hỏi, thay hoặc xóa hai dòng ví dụ. Giữ nguyên tên trang và hàng tiêu đề. Mỗi dòng là một câu."),
            ("A   Nội dung", "Nhập văn bản, không cần đánh số. Thêm ảnh hoặc công thức sau khi nhập vào trình soạn đề."),
            ("B   Loại", "Chọn TN cho trắc nghiệm hoặc TL cho tự luận."),
            ("C–F   Lựa chọn", "Với TN, nhập 2–4 lựa chọn liên tiếp từ A đến D. Với TL, để trống cả phần lựa chọn và cột Đúng."),
            ("G   Đúng", "Chọn một chữ cái tương ứng với đáp án đúng, ví dụ C cho lựa chọn thứ ba."),
            ("H–I   Độ khó và điểm", "Chọn Dễ, Trung bình hoặc Khó. Nhập điểm bằng số, tối đa hai chữ số thập phân. Không dùng công thức Excel."),
            ("J   Khóa trộn", "Chọn Có để giữ thứ tự đáp án khi trộn. Chọn Không để cho phép đảo đáp án."),
            ("K   Hướng dẫn chấm", "Chỉ dùng cho TL. Ghi các ý cần đạt và điểm từng ý. Có thể bổ sung trên web trước khi gửi duyệt."),
            ("Kiểm tra", "Lưu dạng .xlsx, tối đa 1.000 câu và 8 MB. Chọn tệp, bấm Kiểm tra tệp và xem lại các câu trước khi lưu.")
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
                r = Enumerable.Repeat("", Cot.Length).ToArray(); r[0] = m.Groups[1].Value; r[1] = "TN"; continue;
            }
            if (r == null) throw new InvalidDataException("Mỗi câu bắt đầu bằng Câu 1. …");
            if (Regex.IsMatch(line, @"^\*?\s*[EF][.)]\s*.+$"))
                throw new InvalidDataException("Mỗi câu chỉ được dùng đáp án A–D. Hãy sửa tệp Word trước khi nhập.");
            m = Regex.Match(line, @"^(\*?)\s*([A-D])[.)]\s*(.+)$");
            if (m.Success)
            {
                var key = m.Groups[2].Value;
                int pos = 2 + key[0] - 'A';
                if (r[pos] != "") throw new InvalidDataException("Nhãn đáp án trùng: " + key);
                r[pos] = m.Groups[3].Value;
                if (m.Groups[1].Value == "*") r[6] += key;
                continue;
            }
            var t = line.Split(':', 2);
            if (t.Length == 2 && t[0].Trim().ToLowerInvariant() is "mức" or "chương") continue; // Mẫu cũ
            int j = t[0].Trim().ToLowerInvariant() switch { "loại" => 1, "đáp án" => 6, "độ khó" => 7, "điểm" => 8, "khóa trộn" => 9, "hướng dẫn chấm" => 10, _ => -1 };
            if (t.Length != 2 || j < 0) throw new InvalidDataException("Không nhận diện được đoạn: " + line[..Math.Min(60, line.Length)]);
            if (j == 10 && r[j] != "") r[j] += "\n";
            if (j == 1) r[j] = t[1].Trim();
            else r[j] += t[1].Trim();
        }
        if (r != null) yield return r;
    }
    static IEnumerable<string[]> Bang(Stream stream)
    {
        using var wb = new XLWorkbook(stream);
        var s = wb.Worksheet("Câu hỏi");
        // Tương thích mẫu cũ có Chương và Mức. Nếu có E hoặc F thì cả hai phải trống.
        var truoc = Cot[..^1];
        string[] coChuong = [.. truoc[..^1], "Chương", truoc[^1]];
        string[] cu = [.. coChuong[..6], "E", "F", .. coChuong[6..]];
        string[] cuCoMuc = [.. cu[..^1], "Mức", cu[^1]];
        var tieuDe = new[] { Cot, truoc, coChuong, cu, cuCoMuc }
            .SelectMany(ds => new[] { ds, ds.Where(x => x != "Điểm").ToArray() })
            .FirstOrDefault(ds => ds.Select((ten, i) => s.Cell(1, i + 1).GetString().Trim() == ten).All(ok => ok))
            ?? throw new InvalidDataException("Sai tiêu đề. Dùng mẫu Excel của hệ thống.");
        var viTri = Cot.Select(ten => Array.IndexOf(tieuDe, ten) + 1).ToArray();
        foreach (var row in s.RowsUsed().Skip(1))
        {
            if (row.CellsUsed().Any(x => x.HasFormula)) throw new InvalidDataException("Chỉ nhập giá trị, không dùng công thức Excel.");
            if (tieuDe[6] == "E" && (!row.Cell(7).IsEmpty() || !row.Cell(8).IsEmpty()))
                throw new InvalidDataException($"Dòng {row.RowNumber()} có hơn 4 lựa chọn. Chỉ dùng đáp án A–D.");
            yield return viTri.Select(i => i == 0 ? "" : row.Cell(i).GetString().Trim()).ToArray();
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
                DoKho = r[7].ToLowerInvariant() switch { "dễ" => "Easy", "" or "vừa" or "trung bình" => "Medium", "khó" => "Hard", _ => "" },
                HuongDanCham = r[10] == "" ? null : r[10],
                KhoaTron = r[9].Equals("Có", StringComparison.OrdinalIgnoreCase)
            };
            if (r[8] != "") q.Diem = decimal.TryParse(r[8].Replace(',', '.'), System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : -1;
            string? loi = r[6] != "" && !Regex.IsMatch(r[6], "^[A-Da-d]$") ? "Đáp án đúng phải là A, B, C hoặc D" : null;
            for (int i = 0; i < 4; i++) if (r[i + 2] != "")
                {
                    if (q.CacDapAn.Count != i) loi = "Thiếu lựa chọn ở giữa";
                    q.CacDapAn.Add(new() { NoiDung = r[i + 2], Dung = r[6].ToUpperInvariant() == ((char)('A' + i)).ToString() });
                }
            if (q.KieuCauHoi == "Essay" && r[6] != "") loi = "Tự luận không có đáp án trắc nghiệm";
            if (q.HuongDanCham != null && q.KieuCauHoi != "Essay") loi = "Chỉ nhập hướng dẫn chấm cho câu tự luận";
            if (q.HuongDanCham is { Length: > 10000 }) loi = "Hướng dẫn chấm tối đa 10.000 ký tự";
            ds.Add(new DongNhapDTO(q, loi ?? TaoDeBLL.Loi(q)));
        }
        if (ds.Count == 0) throw new InvalidDataException("Không có câu hỏi");
        return ds.ToArray();
    }
}
