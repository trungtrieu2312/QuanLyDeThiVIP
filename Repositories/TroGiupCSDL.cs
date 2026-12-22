using MySql.Data.MySqlClient;

namespace QuanLyDeThiAPI.Repositories;

public class TroGiupCSDL
{
    private readonly string _connectionString;

    public TroGiupCSDL(IConfiguration config)
    {
        _connectionString = config.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Thiếu ConnectionStrings:DefaultConnection");
    }

    // Tạo và mở sẵn một kết nối. Nơi gọi phải dùng "using var" để tự đóng.
    public MySqlConnection CreateConnection()
    {
        var conn = new MySqlConnection(_connectionString);
        conn.Open();
        return conn;
    }
}