namespace QuanLyDeThiAPI.Models;

public static class TrangThaiDeThi
{
    public const string Nhap = "Draft";                 // Nháp
    public const string ChoDuyet = "Pending";             // Chờ duyệt
    public const string DaDuyet = "Approved";           // Đã duyệt
    public const string CanSua = "NeedsRevision"; // Yêu cầu chỉnh sửa
    public const string SanSangIn = "ReadyToPrint";   // Sẵn sàng in
    public const string DaIn = "Printed";             // Đã in
}

public static class HanhDongDeThi
{
    public const string Tao = "Create";
    public const string CapNhat = "Update";
    public const string GuiDuyet = "Submit";
    public const string Duyet = "Approve";
    public const string TuChoi = "Reject";
    public const string KiemTra = "Validate";
    public const string SanSangIn = "ReadyToPrint";
    public const string In = "Print";
}

public static class LoaiDeThi
{
    public const string TracNghiem = "MultipleChoice";
    public const string TuLuan = "Essay";
    public const string KetHop = "Mixed";
    public static readonly string[] TatCa = { TracNghiem, TuLuan, KetHop };
}

public static class LoaiCauHoi
{
    public const string TracNghiem = "MultipleChoice";
    public const string TuLuan = "Essay";
    public static readonly string[] TatCa = { TracNghiem, TuLuan };
}

public static class DoKho
{
    public static readonly string[] TatCa = { "Easy", "Medium", "Hard" };
}