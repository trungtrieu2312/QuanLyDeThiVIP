using System.ComponentModel.DataAnnotations;

namespace QuanLyDeThiVIP.DTO;

public class YeuCauKhoaDTO
{
    [Required, StringLength(20)] public string Ma { get; set; } = "";
    [Required, StringLength(150)] public string Ten { get; set; } = "";
}
