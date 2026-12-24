using System.ComponentModel.DataAnnotations;

using System.Text.Json.Serialization;

namespace QuanLyDeThiVIP.DTO;

public class YeuCauBoMon
{
    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn khoa")]
    public int MaKhoa { get; set; }
    [JsonPropertyName("code")]
    [Required(ErrorMessage = "Vui lòng nhập mã bộ môn")]
    [StringLength(20)]
    public string Ma { get; set; } = null!;

    [JsonPropertyName("name")]
    [Required(ErrorMessage = "Vui lòng nhập tên bộ môn")]
    [StringLength(150)]
    public string Ten { get; set; } = null!;
}

public class YeuCauDatTruongBoMon
{
    [JsonPropertyName("userId")]
    public int? MaNguoiDung { get; set; }   // null = bỏ gán Trưởng bộ môn
}

public class YeuCauKichHoat
{
    [JsonPropertyName("isActive")]
    public bool DangHoatDong { get; set; }
}

public class YeuCauMonHoc
{
    [JsonPropertyName("code")]
    [Required(ErrorMessage = "Vui lòng nhập mã môn học")]
    [StringLength(20)]
    public string Ma { get; set; } = null!;

    [JsonPropertyName("name")]
    [Required(ErrorMessage = "Vui lòng nhập tên môn học")]
    [StringLength(150)]
    public string Ten { get; set; } = null!;

    [JsonPropertyName("departmentId")]
    [Required(ErrorMessage = "Vui lòng chọn bộ môn")]
    public int? MaBoMon { get; set; }
}

public class YeuCauDotThi
{
    [JsonPropertyName("name")]
    [Required(ErrorMessage = "Vui lòng nhập tên đợt thi")]
    [StringLength(150)]
    public string Ten { get; set; } = null!;

    [JsonPropertyName("academicYear")]
    [Required(ErrorMessage = "Vui lòng nhập năm học")]
    public string NamHoc { get; set; } = null!;   // dạng 2026-2027

    [JsonPropertyName("semester")]
    [Range(1, 3, ErrorMessage = "Học kỳ phải là 1, 2 hoặc 3")]
    public int HocKy { get; set; }

    [JsonPropertyName("startDate")]
    public DateTime? NgayBatDau { get; set; }
    [JsonPropertyName("endDate")]
    public DateTime? NgayKetThuc { get; set; }
}

public class YeuCauDongDotThi
{
    [JsonPropertyName("isClosed")]
    public bool DaDong { get; set; }
}
