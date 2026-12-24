using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class VaiTroDTO
{
    public int Id { get; set; }
    [JsonPropertyName("name")]
    public string Ten { get; set; } = null!;
    [JsonPropertyName("description")]
    public string? MoTa { get; set; }
}
