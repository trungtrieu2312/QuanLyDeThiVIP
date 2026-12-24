using System.Text.Json;
namespace QuanLyDeThiVIP.DTO;

public record YeuCauLuuNhapDTO(long Lan, int? PhienBan, JsonElement Data);
