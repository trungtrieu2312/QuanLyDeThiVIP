using System.Security.Cryptography;
using System.Text.Json.Serialization;
using UglyToad.PdfPig;

namespace QuanLyDeThiVIP.BLL;

public class KhoPdf
{
    private readonly string _goc;
    public KhoPdf(ThuMucUngDung moiTruong, IConfiguration cauHinh)
    {
        _goc = Path.GetFullPath(cauHinh["KhoPdf"] ?? "LuuTru", moiTruong.ContentRootPath);
        var web = Path.GetFullPath(moiTruong.WebRootPath);
        if ((_goc + Path.DirectorySeparatorChar).StartsWith(web + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Kho đề phải ở ngoài thư mục web.");
    }

    private static string Bam(byte[] noiDung) => Convert.ToHexString(SHA256.HashData(noiDung));

    private static async Task<byte[]> KiemTra(TepNhapDTO tep)
    {
        if (tep.Length is < 8 or > 20971520 || !Path.GetExtension(tep.FileName).Equals(".pdf", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Mỗi tệp phải là PDF tối đa 20 MB.");
        var noiDung = new byte[tep.Length];
        using var luong = tep.OpenReadStream();
        await luong.ReadExactlyAsync(noiDung);
        try
        {
            if (!noiDung.AsSpan().StartsWith("%PDF-"u8) || noiDung.AsSpan().LastIndexOf("%%EOF"u8) < 0)
                throw new InvalidDataException();
            using var taiLieu = PdfDocument.Open(noiDung);
            if (taiLieu.IsEncrypted || taiLieu.NumberOfPages is < 1 or > 300) throw new InvalidDataException();
            foreach (var trang in taiLieu.GetPages())
                if (trang.Width <= 0 || trang.Height <= 0) throw new InvalidDataException();
        }
        catch (Exception loi) when (loi is not OutOfMemoryException)
        {
            throw new InvalidDataException("Cần PDF đọc được, không mã hóa, từ 1 đến 300 trang.");
        }
        return noiDung;
    }

    public async Task<BanPdfDTO> Luu(TepNhapDTO de, TepNhapDTO? dapAn, int khoa, int boMon, int nguoiTao, int ban, string ten)
    {
        var noiDung = await KiemTra(de);
        var loiGiai = dapAn == null ? null : await KiemTra(dapAn);
        // Dùng ID ổn định, không dùng tên tệp do trình duyệt gửi làm đường dẫn.
        string thuMuc = $"Khoa-{khoa}/BM-{boMon}/GV-{nguoiTao}/{Guid.NewGuid():N}/V{ban}";
        var ketQua = new BanPdfDTO(ban, ten, DateTime.Now, null, thuMuc, Bam(noiDung), loiGiai == null ? null : Bam(loiGiai));
        var dich = Path.Combine(_goc, thuMuc);
        Directory.CreateDirectory(dich);
        try
        {
            await File.WriteAllBytesAsync(Path.Combine(dich, "DeThi.pdf"), noiDung);
            if (loiGiai != null) await File.WriteAllBytesAsync(Path.Combine(dich, "DapAn.pdf"), loiGiai);
            return ketQua;
        }
        catch { HuyBanTam(ketQua); throw; }
    }

    public void XoaBanNhap(string thuMuc, int nguoiTao)
    {
        // Chỉ chấp nhận cấu trúc do Luu tạo, không đi qua đường dẫn liên kết.
        if (!System.Text.RegularExpressions.Regex.IsMatch(thuMuc,
            $@"\AKhoa-[0-9]+/BM-[0-9]+/GV-{nguoiTao}/[0-9a-f]{{32}}/V[0-9]+\z"))
            throw new InvalidDataException("Thư mục PDF không hợp lệ.");
        var dich = _goc;
        foreach (var phan in thuMuc.Split('/'))
        {
            dich = Path.Combine(dich, phan);
            if (!Directory.Exists(dich)) return;
            if ((File.GetAttributes(dich) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Thư mục PDF là liên kết.");
        }
        XoaTep(dich);
    }

    public void HuyBanTam(BanPdfDTO ban) => XoaTep(Path.Combine(_goc, ban.ThuMuc));

    private static void XoaTep(string dich)
    {
        File.Delete(Path.Combine(dich, "DeThi.pdf"));
        File.Delete(Path.Combine(dich, "DapAn.pdf"));
        Directory.Delete(dich);
        Directory.Delete(Path.GetDirectoryName(dich)!);
    }

    public byte[]? Doc(BanPdfDTO? ban, bool dapAn = false)
    {
        if (ban == null || (dapAn && !ban.CoDapAn)) return null;
        string tep = Path.Combine(_goc, ban.ThuMuc, dapAn ? "DapAn.pdf" : "DeThi.pdf");
        try
        {
            var duLieu = File.ReadAllBytes(tep);
            return Bam(duLieu) == (dapAn ? ban.BamDapAn : ban.BamDe) ? duLieu : null;
        }
        catch (IOException) { return null; }
    }
}
