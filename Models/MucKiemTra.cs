namespace QuanLyDeThiAPI.Models;

// Một mục trong bảng kiểm tra tính hợp lệ
public record MucKiemTra(string Name, bool Passed, string Message);