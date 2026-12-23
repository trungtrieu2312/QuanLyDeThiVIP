using System.Text.Json.Serialization;

namespace QuanLyDeThiAPI.Models;

public class DapAn
{
    public int Id { get; set; }
    [JsonPropertyName("questionId")]
    public int MaCauHoi { get; set; }
    [JsonPropertyName("label")]
    public string Nhan { get; set; } = null!;   // A, B, C, D
    [JsonPropertyName("content")]
    public string NoiDung { get; set; } = null!;
    [JsonPropertyName("isCorrect")]
    public bool Dung { get; set; }
}