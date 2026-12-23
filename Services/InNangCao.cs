using Microsoft.Playwright;
using QuanLyDeThiAPI.Models;
using System.Net;

namespace QuanLyDeThiAPI.Services;

// Dùng cùng bộ hiển thị với trang duyệt. Mỗi lượt in dùng một trình duyệt riêng, không truy cập mạng.
public class InNangCao(IWebHostEnvironment moiTruong, IConfiguration cauHinh)
{
    private readonly SemaphoreSlim _luotIn = new(2);

    private string? TimTrinhDuyet()
    {
        if (!string.IsNullOrWhiteSpace(cauHinh["TrinhDuyetPdf"])) return cauHinh["TrinhDuyetPdf"];
        foreach (var muc in new[] { Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.LocalApplicationData })
        {
            var goc = Environment.GetFolderPath(muc);
            if (string.IsNullOrEmpty(goc)) continue;
            foreach (var ten in new[] { "Microsoft/Edge/Application/msedge.exe", "Google/Chrome/Application/chrome.exe" })
            {
                var tep = Path.Combine(goc, ten);
                if (File.Exists(tep)) return tep;
            }
        }
        return new[] { "/usr/bin/chromium", "/usr/bin/google-chrome", "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome" }.FirstOrDefault(File.Exists);
    }

    public async Task<byte[]> TaoPdf(DeThi de, CancellationToken huy)
    {
        await _luotIn.WaitAsync(huy);
        try
        {
            using var congCu = await Playwright.CreateAsync();
            await using var trinhDuyet = await congCu.Chromium.LaunchAsync(new() { ExecutablePath = TimTrinhDuyet(), Headless = true });
            var trang = await trinhDuyet.NewPageAsync(new() { Offline = true });
            await trang.RouteAsync("**/*", yeuCau => yeuCau.AbortAsync());
            await trang.SetContentAsync("""
                <!DOCTYPE html><html lang="vi"><meta charset="utf-8">
                <meta http-equiv="Content-Security-Policy" content="default-src 'none'; img-src data:; style-src 'unsafe-inline'; script-src 'unsafe-inline'">
                <style>
                body{font:12pt/1.5 Arial,sans-serif;overflow-wrap:anywhere;margin:0;width:170mm}
                h1,h2,h3{text-align:center;margin:0}h1{font-size:20pt}h2{font-size:14pt}h3{font-size:13pt;font-weight:normal}
                p{white-space:pre-wrap;margin:10px 0}section{margin:12px 0;break-inside:avoid}
                section div{padding-left:20px;break-inside:avoid}math{break-inside:avoid}
                </style><body></body></html>
                """);
            string Tep(string ten) => Path.Combine(moiTruong.WebRootPath, ten);
            await trang.AddStyleTagAsync(new() { Path = Tep("css/noi-dung.css") });
            await trang.AddScriptTagAsync(new() { Path = Tep("thu-vien/temml/temml.min.js") });
            await trang.AddScriptTagAsync(new() { Path = Tep("js/noi-dung.js") });
            // Chỉ chuyển nhãn và nội dung đáp án sang trang in.
            await trang.EvaluateAsync("""
                async de => {
                    const them = (ten,chu) => {
                        const the = document.createElement(ten);
                        the.textContent = chu;
                        document.body.append(the);
                        return the;
                    };
                    them('h1','ĐỀ THI');
                    them('h2',de.mon);
                    them('h3',de.ten);
                    them('p',de.thongTin);
                    them('hr','');
                    for (const cau of de.cauHoi) {
                        if(cau.doan)them('p',cau.doan);
                        const muc=them('section','');
                        const nhan=document.createElement('b');
                        nhan.textContent=cau.ten;
                        muc.append(nhan);
                        muc.insertAdjacentHTML('beforeend',NoiDung.hien(cau.chu));
                        for(const dapAn of cau.luaChon) {
                            const dong=document.createElement('div');
                            dong.textContent=dapAn.nhan+'. ';
                            dong.insertAdjacentHTML('beforeend',NoiDung.hien(dapAn.chu));
                            muc.append(dong);
                        }
                    }
                    if(document.querySelector('.loi-soan')) throw Error('Nội dung đề không hợp lệ');
                    await Promise.all([...document.images].map(anh=>anh.decode()));
                    await document.fonts.ready;
                    if(document.body.scrollWidth>document.body.clientWidth+2) throw Error('Nội dung vượt khổ giấy');
                }
                """, new
            {
                mon = $"Môn: {de.TenMonHoc} ({de.MaMon})",
                ten = de.TieuDe,
                thongTin = $"Mã đề: {de.Ma}\n" + (string.IsNullOrEmpty(de.TenDotThi) ? "" : $"Đợt thi: {de.TenDotThi}\n")
                    + $"Thời gian làm bài: {de.SoPhut} phút\nTổng điểm: {de.TongDiem:0.##}"
                    + (string.IsNullOrWhiteSpace(de.GhiChu) ? "" : $"\nGhi chú: {de.GhiChu}"),
                cauHoi = de.CacCauHoi.Select((c, i) => new
                {
                    ten = $"Câu {c.ThuTu} ({c.Diem:0.##} điểm): ",
                    doan = i == 0 || c.Nhom != de.CacCauHoi[i - 1].Nhom ? c.DoanChung : null,
                    chu = c.NoiDung,
                    luaChon = c.CacDapAn.Select(a => new { nhan = a.Nhan, chu = a.NoiDung }).ToArray()
                }).ToArray()
            }).WaitAsync(TimeSpan.FromSeconds(30), huy);
            return await trang.PdfAsync(new()
            {
                Format = "A4",
                PrintBackground = true,
                DisplayHeaderFooter = true,
                Margin = new() { Left = "20mm", Right = "20mm", Top = "20mm", Bottom = "20mm" },
                HeaderTemplate = "<span></span>",
                FooterTemplate = $"<div style='width:100%;text-align:center;font-size:10pt'>Mã đề {WebUtility.HtmlEncode(de.Ma)} · Trang <span class='pageNumber'></span> / <span class='totalPages'></span></div>"
            });
        }
        finally { _luotIn.Release(); }
    }
}
