namespace QuanLyDeThiVIP.DTO;

public record TepNhap(string FileName, long Length, Func<Stream> OpenReadStream);
