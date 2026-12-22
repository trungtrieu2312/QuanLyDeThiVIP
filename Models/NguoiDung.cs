namespace QuanLyDeThiAPI.Models;

public class NguoiDung
{
    public int Id { get; set; }
    public string FullName { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string PasswordHash { get; set; } = null!;
    public int RoleId { get; set; }
    public int? DepartmentId { get; set; }     // Admin, Khảo thí không thuộc bộ môn nào
    public bool IsLocked { get; set; }
    public bool MustChangePassword { get; set; }
    public DateTime? LastLoginAt { get; set; } // Chưa đăng nhập lần nào thì NULL
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public string? RoleName { get; set; }
}