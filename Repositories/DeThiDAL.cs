using MySql.Data.MySqlClient;
using QuanLyDeThiAPI.Models;

namespace QuanLyDeThiAPI.Repositories;

public class DeThiDAL
{
    private readonly TroGiupCSDL _db;

    public DeThiDAL(TroGiupCSDL db)
    {
        _db = db;
    }

    private const string SelectSql =
        "SELECT e.id, e.code, e.title, e.subject_id, e.exam_period_id, e.created_by, e.exam_type, " +
        "e.duration_minutes, e.total_score, e.notes, e.status, e.submitted_at, e.approved_at, " +
        "e.created_at, e.updated_at, " +
        "s.code AS subject_code, s.name AS subject_name, s.department_id AS department_id, " +
        "p.name AS period_name, u.full_name AS creator_name, " +
        "(SELECT COUNT(*) FROM cau_hoi q WHERE q.exam_id = e.id) AS question_count " +
        "FROM de_thi e " +
        "JOIN mon_hoc s ON s.id = e.subject_id " +
        "LEFT JOIN dot_thi p ON p.id = e.exam_period_id " +
        "JOIN nguoi_dung u ON u.id = e.created_by ";

    // ---------- ĐỌC ----------

    // Tham số nào null thì bỏ qua điều kiện đó
    public List<DeThi> Search(int? createdBy, string? keyword, int? subjectId, int? periodId, string? status,
        int? departmentId = null, bool excludeDraft = false , bool approvedOnward = false)
    {
        var list = new List<DeThi>();
        var sql = SelectSql + "WHERE 1 = 1 ";

        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand { Connection = conn };

        if (createdBy.HasValue)
        {
            sql += "AND e.created_by = @creator ";
            cmd.Parameters.AddWithValue("@creator", createdBy.Value);
        }
        if (departmentId.HasValue)
        {
            sql += "AND s.department_id = @dep ";
            cmd.Parameters.AddWithValue("@dep", departmentId.Value);
        }
        if (excludeDraft)
        {
            sql += "AND e.status <> 'Draft' ";
        }
        if (approvedOnward)
        {
            sql += "AND e.status IN ('Approved', 'ReadyToPrint', 'Printed') ";
        }
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            sql += "AND (e.title LIKE @kw OR e.code LIKE @kw OR s.name LIKE @kw) ";
            cmd.Parameters.AddWithValue("@kw", "%" + keyword.Trim() + "%");
        }
        if (subjectId.HasValue)
        {
            sql += "AND e.subject_id = @subject ";
            cmd.Parameters.AddWithValue("@subject", subjectId.Value);
        }
        if (periodId.HasValue)
        {
            sql += "AND e.exam_period_id = @period ";
            cmd.Parameters.AddWithValue("@period", periodId.Value);
        }
        if (!string.IsNullOrWhiteSpace(status))
        {
            sql += "AND e.status = @status ";
            cmd.Parameters.AddWithValue("@status", status);
        }

        cmd.CommandText = sql + "ORDER BY e.updated_at DESC, e.id DESC";
        using var reader = cmd.ExecuteReader();
        while (reader.Read()) list.Add(Map(reader));
        return list;
    }

    public DeThi? GetById(int id, bool withQuestions = false)
    {
        using var conn = _db.CreateConnection();

        DeThi? exam;
        using (var cmd = new MySqlCommand(SelectSql + "WHERE e.id = @id", conn))
        {
            cmd.Parameters.AddWithValue("@id", id);
            using var reader = cmd.ExecuteReader();
            exam = reader.Read() ? Map(reader) : null;
        }   // reader phải đóng xong thì mới chạy được câu lệnh tiếp theo trên cùng kết nối

        if (exam != null && withQuestions)
            exam.Questions = LoadQuestions(conn, id);

        return exam;
    }

    public List<LichSuDeThi> GetHistory(int examId)
    {
        var list = new List<LichSuDeThi>();
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand(
            "SELECT h.id, h.exam_id, h.action, h.from_status, h.to_status, h.performed_by, h.comment, " +
            "h.created_at, u.full_name AS performer_name " +
            "FROM lich_su_de_thi h JOIN nguoi_dung u ON u.id = h.performed_by " +
            "WHERE h.exam_id = @id ORDER BY h.id", conn);
        cmd.Parameters.AddWithValue("@id", examId);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            int from = r.GetOrdinal("from_status");
            int comment = r.GetOrdinal("comment");
            list.Add(new LichSuDeThi
            {
                Id = r.GetInt64("id"),
                ExamId = r.GetInt32("exam_id"),
                Action = r.GetString("action"),
                FromStatus = r.IsDBNull(from) ? null : r.GetString(from),
                ToStatus = r.GetString("to_status"),
                PerformedBy = r.GetInt32("performed_by"),
                Comment = r.IsDBNull(comment) ? null : r.GetString(comment),
                CreatedAt = r.GetDateTime("created_at"),
                PerformerName = r.GetString("performer_name")
            });
        }
        return list;
    }

    // Lịch sử xử lý toàn hệ thống, có lọc và phân trang
    public KetQuaPhanTrang<BanGhiLichSu> SearchHistory(int? examId, int? userId, string? action, string? status,
        DateTime? from, DateTime? to, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        const string baseSql =
            "FROM lich_su_de_thi h " +
            "JOIN de_thi e ON e.id = h.exam_id " +
            "JOIN nguoi_dung u ON u.id = h.performed_by ";

        using var conn = _db.CreateConnection();

        string BuildWhere(MySqlCommand cmd)
        {
            var where = "WHERE 1 = 1 ";
            if (examId.HasValue)
            {
                where += "AND h.exam_id = @exam ";
                cmd.Parameters.AddWithValue("@exam", examId.Value);
            }
            if (userId.HasValue)
            {
                where += "AND h.performed_by = @user ";
                cmd.Parameters.AddWithValue("@user", userId.Value);
            }
            if (!string.IsNullOrWhiteSpace(action))
            {
                where += "AND h.action = @action ";
                cmd.Parameters.AddWithValue("@action", action);
            }
            if (!string.IsNullOrWhiteSpace(status))
            {
                where += "AND h.to_status = @status ";
                cmd.Parameters.AddWithValue("@status", status);
            }
            if (from.HasValue)
            {
                where += "AND h.created_at >= @from ";
                cmd.Parameters.AddWithValue("@from", from.Value.Date);
            }
            if (to.HasValue)
            {
                where += "AND h.created_at < @toEnd ";
                cmd.Parameters.AddWithValue("@toEnd", to.Value.Date.AddDays(1));
            }
            return where;
        }

        var result = new KetQuaPhanTrang<BanGhiLichSu> { Page = page, PageSize = pageSize };

        using (var cmd = new MySqlCommand { Connection = conn })
        {
            cmd.CommandText = "SELECT COUNT(*) " + baseSql + BuildWhere(cmd);
            result.Total = Convert.ToInt32(cmd.ExecuteScalar());
        }

        using (var cmd = new MySqlCommand { Connection = conn })
        {
            cmd.CommandText =
                "SELECT h.id, h.exam_id, e.code, e.title, h.action, h.from_status, h.to_status, " +
                "h.comment, h.created_at, u.full_name AS performer_name " + baseSql + BuildWhere(cmd) +
                $"ORDER BY h.id DESC LIMIT {pageSize} OFFSET {(page - 1) * pageSize}";

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                int from_ = r.GetOrdinal("from_status");
                int comment = r.GetOrdinal("comment");
                result.Items.Add(new BanGhiLichSu
                {
                    Id = r.GetInt64("id"),
                    ExamId = r.GetInt32("exam_id"),
                    ExamCode = r.GetString("code"),
                    ExamTitle = r.GetString("title"),
                    Action = r.GetString("action"),
                    FromStatus = r.IsDBNull(from_) ? null : r.GetString(from_),
                    ToStatus = r.GetString("to_status"),
                    Comment = r.IsDBNull(comment) ? null : r.GetString(comment),
                    PerformerName = r.GetString("performer_name"),
                    CreatedAt = r.GetDateTime("created_at")
                });
            }
        }

        return result;
    }


    // Lịch sử các lần duyệt / yêu cầu chỉnh sửa của một bộ môn, mới nhất trước
    public List<BanGhiDuyet> GetProcessedByDepartment(int departmentId)
    {
        var list = new List<BanGhiDuyet>();
        using var conn = _db.CreateConnection();
        using var cmd = new MySqlCommand(
            "SELECT h.id, h.exam_id, e.code, e.title, s.name AS subject_name, " +
            "h.action, h.to_status, h.comment, h.created_at, u.full_name AS performer_name " +
            "FROM lich_su_de_thi h " +
            "JOIN de_thi e ON e.id = h.exam_id " +
            "JOIN mon_hoc s ON s.id = e.subject_id " +
            "JOIN nguoi_dung u ON u.id = h.performed_by " +
            "WHERE s.department_id = @dep AND h.action IN ('Approve', 'Reject') " +
            "ORDER BY h.id DESC", conn);
        cmd.Parameters.AddWithValue("@dep", departmentId);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            int comment = r.GetOrdinal("comment");
            list.Add(new BanGhiDuyet
            {
                Id = r.GetInt64("id"),
                ExamId = r.GetInt32("exam_id"),
                ExamCode = r.GetString("code"),
                ExamTitle = r.GetString("title"),
                SubjectName = r.GetString("subject_name"),
                Action = r.GetString("action"),
                Result = r.GetString("to_status"),
                Comment = r.IsDBNull(comment) ? null : r.GetString(comment),
                PerformerName = r.GetString("performer_name"),
                CreatedAt = r.GetDateTime("created_at")
            });
        }
        return list;
    }

    // ---------- GHI (dùng transaction: lưu hết hoặc không lưu gì) ----------

    public int Insert(DeThi e, List<CauHoi> questions)
    {
        using var conn = _db.CreateConnection();
        using var tx = conn.BeginTransaction();   // không Commit thì tự Rollback khi ra khỏi hàm

        int id;
        using (var cmd = new MySqlCommand(
            "INSERT INTO de_thi (code, title, subject_id, exam_period_id, created_by, exam_type, " +
            "duration_minutes, total_score, notes, status) " +
            "VALUES (@code, @title, @subject, @period, @creator, @type, @duration, @score, @notes, @status); " +
            "SELECT LAST_INSERT_ID();", conn, tx))
        {
            // Mã tạm, ngay sau đó đổi thành DT00001, DT00002...
            cmd.Parameters.AddWithValue("@code", Guid.NewGuid().ToString("N")[..20]);
            cmd.Parameters.AddWithValue("@title", e.Title);
            cmd.Parameters.AddWithValue("@subject", e.SubjectId);
            cmd.Parameters.AddWithValue("@period", (object?)e.ExamPeriodId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@creator", e.CreatedBy);
            cmd.Parameters.AddWithValue("@type", e.ExamType);
            cmd.Parameters.AddWithValue("@duration", e.DurationMinutes);
            cmd.Parameters.AddWithValue("@score", e.TotalScore);
            cmd.Parameters.AddWithValue("@notes", (object?)e.Notes ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@status", TrangThaiDeThi.Draft);
            id = Convert.ToInt32(cmd.ExecuteScalar());
        }

        using (var cmd = new MySqlCommand("UPDATE de_thi SET code = @code WHERE id = @id", conn, tx))
        {
            cmd.Parameters.AddWithValue("@code", $"DT{id:D5}");
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
        }

        InsertQuestions(conn, tx, id, questions);
        InsertHistory(conn, tx, id, HanhDongDeThi.Create, null, TrangThaiDeThi.Draft, e.CreatedBy, null);

        tx.Commit();
        return id;
    }

    // Cập nhật đề: sửa thông tin, xóa toàn bộ câu hỏi cũ rồi ghi lại câu hỏi mới
    public void Update(DeThi e, List<CauHoi> questions, int userId)
    {
        using var conn = _db.CreateConnection();
        using var tx = conn.BeginTransaction();

        using (var cmd = new MySqlCommand(
            "UPDATE de_thi SET title = @title, subject_id = @subject, exam_period_id = @period, " +
            "exam_type = @type, duration_minutes = @duration, total_score = @score, notes = @notes " +
            "WHERE id = @id", conn, tx))
        {
            cmd.Parameters.AddWithValue("@title", e.Title);
            cmd.Parameters.AddWithValue("@subject", e.SubjectId);
            cmd.Parameters.AddWithValue("@period", (object?)e.ExamPeriodId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@type", e.ExamType);
            cmd.Parameters.AddWithValue("@duration", e.DurationMinutes);
            cmd.Parameters.AddWithValue("@score", e.TotalScore);
            cmd.Parameters.AddWithValue("@notes", (object?)e.Notes ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@id", e.Id);
            cmd.ExecuteNonQuery();
        }

        // Xóa câu hỏi thì đáp án tự bị xóa theo (ON DELETE CASCADE)
        using (var cmd = new MySqlCommand("DELETE FROM cau_hoi WHERE exam_id = @id", conn, tx))
        {
            cmd.Parameters.AddWithValue("@id", e.Id);
            cmd.ExecuteNonQuery();
        }

        InsertQuestions(conn, tx, e.Id, questions);
        InsertHistory(conn, tx, e.Id, HanhDongDeThi.Update, e.Status, e.Status, userId, null);

        tx.Commit();
    }

    // Đổi trạng thái + ghi lịch sử. Trả false nếu đề đã bị đổi trạng thái bởi người khác.
    public bool ChangeStatus(int examId, string fromStatus, string toStatus, string action, int userId, string? comment)
    {
        using var conn = _db.CreateConnection();
        using var tx = conn.BeginTransaction();

        string extra = toStatus == TrangThaiDeThi.Pending ? ", submitted_at = NOW()"
                     : toStatus == TrangThaiDeThi.Approved ? ", approved_at = NOW()"
                     : "";

        int rows;
        using (var cmd = new MySqlCommand(
            "UPDATE de_thi SET status = @to" + extra + " WHERE id = @id AND status = @from", conn, tx))
        {
            cmd.Parameters.AddWithValue("@to", toStatus);
            cmd.Parameters.AddWithValue("@id", examId);
            cmd.Parameters.AddWithValue("@from", fromStatus);   // chặn 2 người đổi cùng lúc
            rows = cmd.ExecuteNonQuery();
        }
        if (rows == 0) return false;

        InsertHistory(conn, tx, examId, action, fromStatus, toStatus, userId, comment);
        tx.Commit();
        return true;
    }

    // ---------- HÀM PHỤ ----------

    private static void InsertQuestions(MySqlConnection conn, MySqlTransaction tx, int examId, List<CauHoi> questions)
    {
        int order = 1;
        foreach (var q in questions)
        {
            int questionId;
            using (var cmd = new MySqlCommand(
                "INSERT INTO cau_hoi (exam_id, order_no, content, question_type, difficulty, score) " +
                "VALUES (@exam, @order, @content, @type, @diff, @score); SELECT LAST_INSERT_ID();", conn, tx))
            {
                cmd.Parameters.AddWithValue("@exam", examId);
                cmd.Parameters.AddWithValue("@order", order++);
                cmd.Parameters.AddWithValue("@content", q.Content);
                cmd.Parameters.AddWithValue("@type", q.QuestionType);
                cmd.Parameters.AddWithValue("@diff", q.Difficulty);
                cmd.Parameters.AddWithValue("@score", q.Score);
                questionId = Convert.ToInt32(cmd.ExecuteScalar());
            }

            for (int i = 0; i < q.Options.Count; i++)
            {
                using var cmd = new MySqlCommand(
                    "INSERT INTO dap_an (question_id, label, content, is_correct) " +
                    "VALUES (@q, @label, @content, @correct)", conn, tx);
                cmd.Parameters.AddWithValue("@q", questionId);
                cmd.Parameters.AddWithValue("@label", ((char)('A' + i)).ToString());   // A, B, C, D...
                cmd.Parameters.AddWithValue("@content", q.Options[i].Content);
                cmd.Parameters.AddWithValue("@correct", q.Options[i].IsCorrect);
                cmd.ExecuteNonQuery();
            }
        }
    }

    private static void InsertHistory(MySqlConnection conn, MySqlTransaction tx, int examId,
        string action, string? from, string to, int userId, string? comment)
    {
        using var cmd = new MySqlCommand(
            "INSERT INTO lich_su_de_thi (exam_id, action, from_status, to_status, performed_by, comment) " +
            "VALUES (@exam, @action, @from, @to, @user, @comment)", conn, tx);
        cmd.Parameters.AddWithValue("@exam", examId);
        cmd.Parameters.AddWithValue("@action", action);
        cmd.Parameters.AddWithValue("@from", (object?)from ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@to", to);
        cmd.Parameters.AddWithValue("@user", userId);
        cmd.Parameters.AddWithValue("@comment", (object?)comment ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    private static List<CauHoi> LoadQuestions(MySqlConnection conn, int examId)
    {
        var questions = new List<CauHoi>();

        using (var cmd = new MySqlCommand(
            "SELECT id, exam_id, order_no, content, question_type, difficulty, score " +
            "FROM cau_hoi WHERE exam_id = @id ORDER BY order_no", conn))
        {
            cmd.Parameters.AddWithValue("@id", examId);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                questions.Add(new CauHoi
                {
                    Id = r.GetInt32("id"),
                    ExamId = r.GetInt32("exam_id"),
                    OrderNo = r.GetInt32("order_no"),
                    Content = r.GetString("content"),
                    QuestionType = r.GetString("question_type"),
                    Difficulty = r.GetString("difficulty"),
                    Score = r.GetDecimal("score")
                });
            }
        }

        if (questions.Count == 0) return questions;

        var byId = questions.ToDictionary(q => q.Id);
        using (var cmd = new MySqlCommand(
            "SELECT o.id, o.question_id, o.label, o.content, o.is_correct " +
            "FROM dap_an o JOIN cau_hoi q ON q.id = o.question_id " +
            "WHERE q.exam_id = @id ORDER BY o.question_id, o.label", conn))
        {
            cmd.Parameters.AddWithValue("@id", examId);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                byId[r.GetInt32("question_id")].Options.Add(new DapAn
                {
                    Id = r.GetInt32("id"),
                    QuestionId = r.GetInt32("question_id"),
                    Label = r.GetString("label"),
                    Content = r.GetString("content"),
                    IsCorrect = r.GetBoolean("is_correct")
                });
            }
        }

        return questions;
    }

    private static DeThi Map(MySqlDataReader r)
    {
        int period = r.GetOrdinal("exam_period_id");
        int notes = r.GetOrdinal("notes");
        int submitted = r.GetOrdinal("submitted_at");
        int approved = r.GetOrdinal("approved_at");
        int periodName = r.GetOrdinal("period_name");

        return new DeThi
        {
            Id = r.GetInt32("id"),
            Code = r.GetString("code"),
            Title = r.GetString("title"),
            SubjectId = r.GetInt32("subject_id"),
            ExamPeriodId = r.IsDBNull(period) ? null : r.GetInt32(period),
            CreatedBy = r.GetInt32("created_by"),
            ExamType = r.GetString("exam_type"),
            DurationMinutes = r.GetInt32("duration_minutes"),
            TotalScore = r.GetDecimal("total_score"),
            Notes = r.IsDBNull(notes) ? null : r.GetString(notes),
            Status = r.GetString("status"),
            SubmittedAt = r.IsDBNull(submitted) ? null : r.GetDateTime(submitted),
            ApprovedAt = r.IsDBNull(approved) ? null : r.GetDateTime(approved),
            CreatedAt = r.GetDateTime("created_at"),
            UpdatedAt = r.GetDateTime("updated_at"),
            SubjectCode = r.GetString("subject_code"),
            SubjectName = r.GetString("subject_name"),
            DepartmentId = r.GetInt32("department_id"),
            ExamPeriodName = r.IsDBNull(periodName) ? null : r.GetString(periodName),
            CreatorName = r.GetString("creator_name"),
            QuestionCount = r.GetInt32("question_count")
        };
    }

    // Ghi một dòng lịch sử mà không đổi trạng thái (ví dụ: kiểm tra hợp lệ)
    public void AddHistory(int examId, string action, string status, int userId, string? comment)
    {
        using var conn = _db.CreateConnection();
        using var tx = conn.BeginTransaction();
        InsertHistory(conn, tx, examId, action, status, status, userId, comment);
        tx.Commit();
    }
    // Ghi nhật ký in; nếu là lần in đầu tiên thì chuyển đề sang Printed. Tất cả trong một transaction.
    public void RecordPrint(int examId, string currentStatus, int userId, int copies, string outputType)
    {
        using var conn = _db.CreateConnection();
        using var tx = conn.BeginTransaction();

        using (var cmd = new MySqlCommand(
            "INSERT INTO nhat_ky_in (exam_id, printed_by, copies, output_type) " +
            "VALUES (@exam, @user, @copies, @type)", conn, tx))
        {
            cmd.Parameters.AddWithValue("@exam", examId);
            cmd.Parameters.AddWithValue("@user", userId);
            cmd.Parameters.AddWithValue("@copies", copies);
            cmd.Parameters.AddWithValue("@type", outputType);
            cmd.ExecuteNonQuery();
        }

        string from = currentStatus;
        if (currentStatus == TrangThaiDeThi.ReadyToPrint)
        {
            using var cmd = new MySqlCommand(
                "UPDATE de_thi SET status = 'Printed' WHERE id = @id AND status = 'ReadyToPrint'", conn, tx);
            cmd.Parameters.AddWithValue("@id", examId);
            // 0 dòng nghĩa là người khác vừa in đề này trước, coi như đây là lần in bổ sung
            if (cmd.ExecuteNonQuery() == 0) from = TrangThaiDeThi.Printed;
        }

        string how = outputType == "Print" ? "in trực tiếp" : "xuất PDF";
        InsertHistory(conn, tx, examId, HanhDongDeThi.Print, from, TrangThaiDeThi.Printed, userId, $"{copies} bản, {how}");

        tx.Commit();
    }
}