using MySql.Data.MySqlClient;

namespace QuanLyDeThiVIP.DAL;

public class TroGiupCSDL
{
    private readonly string _chuoiKetNoi;

    public TroGiupCSDL(string chuoiKetNoi)
    {
        var cauHinh = new MySqlConnectionStringBuilder(chuoiKetNoi);
        if (!string.Equals(cauHinh.Database, "quanlydethivip", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Cần cấu hình đúng CSDL quanlydethivip cho ứng dụng VIP.");
        _chuoiKetNoi = cauHinh.ConnectionString;
    }

    // Tạo và mở sẵn một kết nối. Nơi gọi phải dùng "using var" để tự đóng.
    public MySqlConnection TaoKetNoi()
    {
        var ketNoi = new MySqlConnection(_chuoiKetNoi);
        ketNoi.Open();
        return ketNoi;
    }
}
