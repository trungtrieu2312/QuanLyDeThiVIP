using MySql.Data.MySqlClient;

namespace QuanLyDeThiAPI.Repositories;

public class TroGiupCSDL
{
    private readonly string _chuoiKetNoi;

    public TroGiupCSDL(IConfiguration cauHinh)
    {
        _chuoiKetNoi = cauHinh.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Thiếu ConnectionStrings:DefaultConnection");
    }

    // Tạo và mở sẵn một kết nối. Nơi gọi phải dùng "using var" để tự đóng.
    public MySqlConnection TaoKetNoi()
    {
        var ketNoi = new MySqlConnection(_chuoiKetNoi);
        ketNoi.Open();
        return ketNoi;
    }
}