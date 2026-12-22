using MySql.Data.MySqlClient;
using QuanLyDeThiAPI.Models;

namespace QuanLyDeThiAPI.Repositories;

public class ThongKeDAL
{
    private readonly TroGiupCSDL _db;

    public ThongKeDAL(TroGiupCSDL db)
    {
        _db = db;
    }

    public StatsDto LayThongKe()
    {
        using var conn = _db.CreateConnection();

        // Bảo đảm trạng thái nào cũng có mặt (kể cả khi chưa có đề nào), theo đúng thứ tự quy trình
        var byStatus = ReadPairs(conn, "SELECT status, COUNT(*) FROM de_thi GROUP BY status")
            .ToDictionary(x => x.Name, x => x.Count);
        var statusOrder = new[]
        {
            TrangThaiDeThi.Draft, TrangThaiDeThi.Pending, TrangThaiDeThi.NeedsRevision,
            TrangThaiDeThi.Approved, TrangThaiDeThi.ReadyToPrint, TrangThaiDeThi.Printed
        };

        return new StatsDto
        {
            TotalUsers = Scalar(conn, "SELECT COUNT(*) FROM nguoi_dung"),
            LockedUsers = Scalar(conn, "SELECT COUNT(*) FROM nguoi_dung WHERE is_locked = 1"),
            TotalDepartments = Scalar(conn, "SELECT COUNT(*) FROM bo_mon"),
            TotalSubjects = Scalar(conn, "SELECT COUNT(*) FROM mon_hoc"),
            TotalExamPeriods = Scalar(conn, "SELECT COUNT(*) FROM dot_thi"),
            TotalExams = Scalar(conn, "SELECT COUNT(*) FROM de_thi"),
            PrintEvents = Scalar(conn, "SELECT COUNT(*) FROM nhat_ky_in"),
            TotalCopies = Scalar(conn, "SELECT COALESCE(SUM(copies), 0) FROM nhat_ky_in"),

            ExamsByStatus = statusOrder.Select(s => new MucDem(s, byStatus.GetValueOrDefault(s))).ToList(),

            ExamsByDepartment = ReadPairs(conn,
                "SELECT d.name, COUNT(e.id) " +
                "FROM bo_mon d " +
                "LEFT JOIN mon_hoc s ON s.department_id = d.id " +
                "LEFT JOIN de_thi e ON e.subject_id = s.id " +
                "GROUP BY d.id, d.name ORDER BY d.name"),

            ExamsBySubject = ReadPairs(conn,
                "SELECT s.name, COUNT(e.id) AS c " +
                "FROM mon_hoc s JOIN de_thi e ON e.subject_id = s.id " +
                "GROUP BY s.id, s.name ORDER BY c DESC, s.name LIMIT 10"),

            ExamsByTeacher = ReadPairs(conn,
                "SELECT u.full_name, COUNT(e.id) AS c " +
                "FROM nguoi_dung u JOIN de_thi e ON e.created_by = u.id " +
                "GROUP BY u.id, u.full_name ORDER BY c DESC, u.full_name LIMIT 10"),

            UsersByRole = ReadPairs(conn,
                "SELECT r.name, COUNT(u.id) " +
                "FROM vai_tro r LEFT JOIN nguoi_dung u ON u.role_id = r.id " +
                "GROUP BY r.id, r.name ORDER BY r.id")
        };
    }

    private static int Scalar(MySqlConnection conn, string sql)
    {
        using var cmd = new MySqlCommand(sql, conn);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    // Đọc kết quả dạng (tên, số lượng)
    private static List<MucDem> ReadPairs(MySqlConnection conn, string sql)
    {
        var list = new List<MucDem>();
        using var cmd = new MySqlCommand(sql, conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new MucDem(r.GetString(0), Convert.ToInt32(r.GetValue(1))));
        return list;
    }
}