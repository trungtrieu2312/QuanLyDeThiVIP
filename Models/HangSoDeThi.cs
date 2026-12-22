namespace QuanLyDeThiAPI.Models;

public static class TrangThaiDeThi
{
    public const string Draft = "Draft";                 // Nháp
    public const string Pending = "Pending";             // Chờ duyệt
    public const string Approved = "Approved";           // Đã duyệt
    public const string NeedsRevision = "NeedsRevision"; // Yêu cầu chỉnh sửa
    public const string ReadyToPrint = "ReadyToPrint";   // Sẵn sàng in
    public const string Printed = "Printed";             // Đã in
}

public static class HanhDongDeThi
{
    public const string Create = "Create";
    public const string Update = "Update";
    public const string Submit = "Submit";
    public const string Approve = "Approve";
    public const string Reject = "Reject";
    public const string Validate = "Validate";
    public const string ReadyToPrint = "ReadyToPrint";
    public const string Print = "Print";
}

public static class LoaiDeThi
{
    public const string MultipleChoice = "MultipleChoice";
    public const string Essay = "Essay";
    public const string Mixed = "Mixed";
    public static readonly string[] All = { MultipleChoice, Essay, Mixed };
}

public static class LoaiCauHoi
{
    public const string MultipleChoice = "MultipleChoice";
    public const string Essay = "Essay";
    public static readonly string[] All = { MultipleChoice, Essay };
}

public static class DoKho
{
    public static readonly string[] All = { "Easy", "Medium", "Hard" };
}