using System.Globalization;
using QuanLyDeThiAPI.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuanLyDeThiAPI.Services;

public class DichVuXuatPdf
{
    private static readonly CultureInfo Vi = new("vi-VN");

    static DichVuXuatPdf()
    {
        // Bản Community miễn phí cho dự án học tập
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.UseSystemFonts = true;
    }

    // exam phải được nạp đủ câu hỏi và đáp án (GetById với withQuestions = true)
    public byte[] TaoPdfDeThi(DeThi deThi)
    {
        var taiLieu = Document.Create(khung =>
        {
            khung.Page(trang =>
            {
                trang.Size(PageSizes.A4);
                trang.Margin(2, Unit.Centimetre);
                // Arial có đủ dấu tiếng Việt trên Windows
                trang.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(12));

                trang.Content().Column(cot =>
                {
                    cot.Spacing(10);

                    // ----- Phần đầu đề -----
                    cot.Item().AlignCenter().Text("ĐỀ THI").Bold().FontSize(20);
                    cot.Item().AlignCenter().Text($"Môn: {deThi.TenMonHoc} ({deThi.MaMon})").Bold().FontSize(14);
                    cot.Item().AlignCenter().Text(deThi.TieuDe).FontSize(13);

                    cot.Item().Column(thongTin =>
                    {
                        thongTin.Spacing(2);
                        thongTin.Item().Text($"Mã đề: {deThi.Ma}");
                        if (!string.IsNullOrEmpty(deThi.TenDotThi))
                            thongTin.Item().Text($"Đợt thi: {deThi.TenDotThi}");
                        thongTin.Item().Text($"Thời gian làm bài: {deThi.SoPhut} phút");
                        thongTin.Item().Text($"Tổng điểm: {deThi.TongDiem.ToString("0.##", Vi)}");
                        if (!string.IsNullOrWhiteSpace(deThi.GhiChu))
                            thongTin.Item().Text($"Ghi chú: {deThi.GhiChu}").Italic();
                    });

                    cot.Item().LineHorizontal(1);

                    // ----- Câu hỏi -----
                    foreach (var cauHoi in deThi.CacCauHoi)
                    {
                        // ShowEntire: không để một câu bị cắt đôi giữa 2 trang
                        cot.Item().ShowEntire().Column(qc =>
                        {
                            qc.Spacing(3);

                            qc.Item().Text(t =>
                            {
                                t.Span($"Câu {cauHoi.ThuTu} ").Bold();
                                t.Span($"({cauHoi.Diem.ToString("0.##", Vi)} điểm): ").Italic();
                                t.Span(cauHoi.NoiDung);
                            });

                            foreach (var dapAn in cauHoi.CacDapAn)
                                qc.Item().PaddingLeft(20).Text($"{dapAn.Nhan}. {dapAn.NoiDung}");
                        });
                    }
                });

                trang.Footer().AlignCenter().Text(vanBan =>
                {
                    vanBan.DefaultTextStyle(x => x.FontSize(9));
                    vanBan.Span($"Mã đề {deThi.Ma} - Trang ");
                    vanBan.CurrentPageNumber();
                    vanBan.Span(" / ");
                    vanBan.TotalPages();
                });
            });
        });

        return taiLieu.GeneratePdf();
    }
}