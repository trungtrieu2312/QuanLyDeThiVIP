using System.Globalization;
using QuanLyDeThiAPI.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace QuanLyDeThiAPI.Services;

public class XuatPdfService
{
    private static readonly CultureInfo Vi = new("vi-VN");

    static XuatPdfService()
    {
        // Bản Community miễn phí cho dự án học tập
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.UseSystemFonts = true;
    }

    // exam phải được nạp đủ câu hỏi và đáp án (GetById với withQuestions = true)
    public byte[] TaoPdfDeThi(DeThi deThi)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                // Arial có đủ dấu tiếng Việt trên Windows
                page.DefaultTextStyle(x => x.FontFamily("Arial").FontSize(12));

                page.Content().Column(col =>
                {
                    col.Spacing(10);

                    // ----- Phần đầu đề -----
                    col.Item().AlignCenter().Text("ĐỀ THI").Bold().FontSize(20);
                    col.Item().AlignCenter().Text($"Môn: {deThi.SubjectName} ({deThi.SubjectCode})").Bold().FontSize(14);
                    col.Item().AlignCenter().Text(deThi.Title).FontSize(13);

                    col.Item().Column(info =>
                    {
                        info.Spacing(2);
                        info.Item().Text($"Mã đề: {deThi.Code}");
                        if (!string.IsNullOrEmpty(deThi.ExamPeriodName))
                            info.Item().Text($"Đợt thi: {deThi.ExamPeriodName}");
                        info.Item().Text($"Thời gian làm bài: {deThi.DurationMinutes} phút");
                        info.Item().Text($"Tổng điểm: {deThi.TotalScore.ToString("0.##", Vi)}");
                        if (!string.IsNullOrWhiteSpace(deThi.Notes))
                            info.Item().Text($"Ghi chú: {deThi.Notes}").Italic();
                    });

                    col.Item().LineHorizontal(1);

                    // ----- Câu hỏi -----
                    foreach (var cauHoi in deThi.Questions)
                    {
                        // ShowEntire: không để một câu bị cắt đôi giữa 2 trang
                        col.Item().ShowEntire().Column(qc =>
                        {
                            qc.Spacing(3);

                            qc.Item().Text(t =>
                            {
                                t.Span($"Câu {cauHoi.OrderNo} ").Bold();
                                t.Span($"({cauHoi.Score.ToString("0.##", Vi)} điểm): ").Italic();
                                t.Span(cauHoi.Content);
                            });

                            foreach (var dapAn in cauHoi.Options)
                                qc.Item().PaddingLeft(20).Text($"{dapAn.Label}. {dapAn.Content}");
                        });
                    }
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.DefaultTextStyle(x => x.FontSize(9));
                    text.Span($"Mã đề {deThi.Code} - Trang ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        });

        return document.GeneratePdf();
    }
}