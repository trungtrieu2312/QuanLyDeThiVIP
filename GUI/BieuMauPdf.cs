using System.ComponentModel.DataAnnotations;

namespace QuanLyDeThiVIP.GUI;

public class BieuMauPdf
{
    public int? Id { get; set; }
    public int? PhienBan { get; set; }
    [Required, StringLength(200)] public string TieuDe { get; set; } = "";
    [Range(1, int.MaxValue)] public int Mon { get; set; }
    [Range(1, int.MaxValue)] public int Dot { get; set; }
    [Range(1, 600)] public int Phut { get; set; }
    [Range(0.01, 999)] public decimal Diem { get; set; }
    [Required] public string Loai { get; set; } = "";
    [StringLength(2000)] public string? GhiChu { get; set; }
    [Required] public IFormFile De { get; set; } = null!;
    public IFormFile? DapAn { get; set; }

    public YeuCauPdfDTO ChuyenDoi() => new()
    {
        Id = Id, PhienBan = PhienBan, TieuDe = TieuDe, Mon = Mon, Dot = Dot,
        Phut = Phut, Diem = Diem, Loai = Loai, GhiChu = GhiChu,
        De = new(De.FileName, De.Length, De.OpenReadStream),
        DapAn = DapAn == null ? null : new(DapAn.FileName, DapAn.Length, DapAn.OpenReadStream)
    };
}
