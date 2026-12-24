using System.Security.Cryptography;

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

    public void XoaBanNhap(string thuMuc, int nguoiTao)
    {
        // Chỉ chấp nhận cấu trúc kho PDF cũ, không đi qua đường dẫn liên kết.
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
