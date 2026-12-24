namespace QuanLyDeThiVIP.DTO;

public record YeuCauMaTranDTO(string Ten, List<OMaTranDTO> Dong, bool Luu, int[]? LoaiTru = null, int Id = 0, int Lan = 0);
