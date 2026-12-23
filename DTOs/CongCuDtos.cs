using System.Text.Json;
using QuanLyDeThiAPI.Services;
namespace QuanLyDeThiAPI.DTOs;

public record Nhap(long Lan, int? PhienBan, JsonElement Data);
public record Giao(int Mon, int Nguoi, int Dot, int So, DateOnly Han);
public record Tron(int PhienBan, int Dau, int So, bool Cau, bool Dap, int[] Khoa);
public record Dong(int Id, int Lan, int Chuong, int Muc, YeuCauCauHoi Cau);
public record MaTran(string Ten, List<OMaTran> Dong, bool Luu, int[]? LoaiTru = null, int Id = 0, int Lan = 0);
public class LocCauHoi
{
    public int Trang { get; set; } = 1;
    public int Co { get; set; } = 20;
    public int Chuong { get; set; }
    public int Muc { get; set; }
    public string? Loai { get; set; }
    public string? Kho { get; set; }
    public string? TrangThai { get; set; }
    public string? Tim { get; set; }
}
