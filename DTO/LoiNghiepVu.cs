namespace QuanLyDeThiVIP.DTO;

public class LoiNghiepVu(string message, int ma = 400) : Exception(message)
{
    public int Ma { get; } = ma;
}
