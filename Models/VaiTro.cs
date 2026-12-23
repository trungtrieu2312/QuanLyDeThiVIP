using System.Text.Json.Serialization;

namespace QuanLyDeThiAPI.Models;

public class VaiTro
{
    public int Id { get; set; }
    [JsonPropertyName("name")]
    public string Ten { get; set; } = null!;
    [JsonPropertyName("description")]
    public string? MoTa { get; set; }
}