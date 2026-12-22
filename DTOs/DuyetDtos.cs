using System.ComponentModel.DataAnnotations;

namespace QuanLyDeThiAPI.DTOs;

public class YeuCauDuyet
{
    [StringLength(1000, ErrorMessage = "Nhận xét tối đa 1000 ký tự")]
    public string? Comment { get; set; }
}

public class YeuCauTuChoi
{
    [Required(ErrorMessage = "Vui lòng nhập nhận xét khi yêu cầu chỉnh sửa")]
    [StringLength(1000, ErrorMessage = "Nhận xét tối đa 1000 ký tự")]
    public string Comment { get; set; } = null!;
}