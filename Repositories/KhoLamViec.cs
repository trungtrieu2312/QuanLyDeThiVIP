using MySql.Data.MySqlClient;
namespace QuanLyDeThiAPI.Repositories;

public sealed class KhoLamViec(MySqlConnection db, MySqlTransaction? tx = null)
{
    private MySqlCommand Lenh(string sql, object?[] args)
    {
        var cmd = new MySqlCommand(sql, db, tx);
        for (int i = 0; i < args.Length; i++) cmd.Parameters.AddWithValue("@p" + i, args[i] ?? DBNull.Value);
        return cmd;
    }
    public List<Dictionary<string, object?>> Doc(string sql, params object?[] args)
    {
        using var cmd = Lenh(sql, args);
        using var r = cmd.ExecuteReader();
        var list = new List<Dictionary<string, object?>>();
        while (r.Read()) list.Add(Enumerable.Range(0, r.FieldCount).ToDictionary(i => r.GetName(i), i => r.IsDBNull(i) ? null : r.GetValue(i)));
        return list;
    }
    public object? GiaTri(string sql, params object?[] args) { using var cmd = Lenh(sql, args); return cmd.ExecuteScalar(); }
    public int Ghi(string sql, params object?[] args) { using var cmd = Lenh(sql, args); return cmd.ExecuteNonQuery(); }
    public int Them(string sql, params object?[] args) { using var cmd = Lenh(sql, args); cmd.ExecuteNonQuery(); return (int)cmd.LastInsertedId; }
}
