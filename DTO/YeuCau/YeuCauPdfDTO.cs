using System.ComponentModel.DataAnnotations;

namespace QuanLyDeThiVIP.DTO;

public class YeuCauPdfDTO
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
    [Required] public TepNhapDTO De { get; set; } = null!;
    public TepNhapDTO? DapAn { get; set; }
}
