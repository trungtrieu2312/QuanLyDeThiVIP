namespace QuanLyDeThiVIP.DTO;

public record TepNhapDTO(string FileName, long Length, Func<Stream> OpenReadStream);
