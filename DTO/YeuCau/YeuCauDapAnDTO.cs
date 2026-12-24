using System.ComponentModel.DataAnnotations;

using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class YeuCauDapAnDTO
{
    public int Id { get; set; }
    [JsonPropertyName("content")]
    [Required(ErrorMessage = "Nội dung đáp án không được để trống")]
    public string NoiDung { get; set; } = null!;

    [JsonPropertyName("isCorrect")]
    public bool Dung { get; set; }
}
