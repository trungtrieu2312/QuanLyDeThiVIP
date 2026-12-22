using System.ComponentModel.DataAnnotations;

namespace QuanLyDeThiAPI.DTOs;

public class YeuCauBoMon
{
    [Required(ErrorMessage = "Vui lòng nhập mã bộ môn")]
    [StringLength(20)]
    public string Code { get; set; } = null!;

    [Required(ErrorMessage = "Vui lòng nhập tên bộ môn")]
    [StringLength(150)]
    public string Name { get; set; } = null!;
}

public class YeuCauDatTruongBoMon
{
    public int? UserId { get; set; }   // null = bỏ gán Trưởng bộ môn
}

public class YeuCauKichHoat
{
    public bool IsActive { get; set; }
}

public class YeuCauMonHoc
{
    [Required(ErrorMessage = "Vui lòng nhập mã môn học")]
    [StringLength(20)]
    public string Code { get; set; } = null!;

    [Required(ErrorMessage = "Vui lòng nhập tên môn học")]
    [StringLength(150)]
    public string Name { get; set; } = null!;

    [Required(ErrorMessage = "Vui lòng chọn bộ môn")]
    public int? DepartmentId { get; set; }
}

public class YeuCauDotThi
{
    [Required(ErrorMessage = "Vui lòng nhập tên đợt thi")]
    [StringLength(150)]
    public string Name { get; set; } = null!;

    [Required(ErrorMessage = "Vui lòng nhập năm học")]
    public string AcademicYear { get; set; } = null!;   // dạng 2026-2027

    [Range(1, 3, ErrorMessage = "Học kỳ phải là 1, 2 hoặc 3")]
    public int Semester { get; set; }

    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
}

public class YeuCauDongDotThi
{
    public bool IsClosed { get; set; }
}