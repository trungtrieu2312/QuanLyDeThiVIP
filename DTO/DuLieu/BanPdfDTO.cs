using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public record BanPdfDTO(int SoBan, string TieuDe, DateTime LucTao, DateTime? LucGui,
    [property: JsonIgnore] string ThuMuc, [property: JsonIgnore] string BamDe,
    [property: JsonIgnore] string? BamDapAn)
{
    public bool CoDapAn => BamDapAn != null;
}
