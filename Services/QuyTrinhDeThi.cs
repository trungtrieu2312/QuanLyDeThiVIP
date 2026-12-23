using QuanLyDeThiAPI.Models;

namespace QuanLyDeThiAPI.Services;

public static class QuyTrinhDeThi
{
    // Giáo viên chỉ được sửa đề đang là Nháp hoặc bị yêu cầu chỉnh sửa
    public static bool CoTheGiaoVienSua(string trangThai) =>
        trangThai == TrangThaiDeThi.Nhap || trangThai == TrangThaiDeThi.CanSua;

    // Kiểm tra nội dung đề đã đủ để gửi duyệt chưa. exam.Questions phải được nạp đủ.
    public static List<string> KiemTraNoiDung(DeThi deThi)
    {
        var loi = new List<string>();

        if (deThi.BanPdf > 0)
        {
            if (!deThi.MaDotThi.HasValue) loi.Add("Đề PDF cần có đợt thi");
            return loi;
        }
        if (deThi.CacCauHoi.Count == 0)
        {
            loi.Add("Đề chưa có câu hỏi nào");
            return loi;
        }

        foreach (var cauHoi in deThi.CacCauHoi)
        {
            if (cauHoi.KieuCauHoi != LoaiCauHoi.TracNghiem) continue;

            if (cauHoi.CacDapAn.Count < 2)
                loi.Add($"Câu {cauHoi.ThuTu}: câu trắc nghiệm cần ít nhất 2 đáp án");
            if (cauHoi.CacDapAn.Count(dapAn => dapAn.Dung) != 1)
                loi.Add($"Câu {cauHoi.ThuTu}: phải có đúng 1 đáp án đúng");
        }

        decimal tong = deThi.CacCauHoi.Sum(cauHoi => cauHoi.Diem);
        if (tong != deThi.TongDiem)
            loi.Add($"Tổng điểm các câu ({tong}) khác tổng điểm của đề ({deThi.TongDiem})");

        return loi;
    }

    // Bảng kiểm tra trước khi in: 4 mục. exam.Questions phải được nạp đủ.
    public static List<MucKiemTra> KiemTraTruocKhiIn(DeThi deThi)
    {
        var danhSach = new List<MucKiemTra>();

        // 1. Trạng thái duyệt
        bool daDuyet = deThi.TrangThai == TrangThaiDeThi.DaDuyet
                     || deThi.TrangThai == TrangThaiDeThi.SanSangIn
                     || deThi.TrangThai == TrangThaiDeThi.DaIn;
        danhSach.Add(new MucKiemTra("Trạng thái duyệt", daDuyet,
            daDuyet ? "Đề đã được Trưởng bộ môn duyệt" : "Đề chưa được duyệt"));

        // 2. Đủ thông tin
        var conThieu = new List<string>();
        if (string.IsNullOrWhiteSpace(deThi.TieuDe)) conThieu.Add("tiêu đề");
        if (deThi.MaDotThi == null) conThieu.Add("đợt thi");
        if (deThi.SoPhut <= 0) conThieu.Add("thời gian làm bài");
        if (deThi.TongDiem <= 0) conThieu.Add("tổng điểm");
        danhSach.Add(new MucKiemTra("Đủ thông tin", conThieu.Count == 0,
            conThieu.Count == 0 ? "Đủ tiêu đề, đợt thi, thời gian, tổng điểm"
                               : "Thiếu: " + string.Join(", ", conThieu)));

        // 3. Đúng định dạng
        var dinhDangLoi = new List<string>();
        if (!LoaiDeThi.TatCa.Contains(deThi.KieuDe))
            dinhDangLoi.Add("Loại đề không hợp lệ");

        foreach (var cauHoi in deThi.CacCauHoi)
        {
            if (string.IsNullOrWhiteSpace(cauHoi.NoiDung))
                dinhDangLoi.Add($"Câu {cauHoi.ThuTu}: nội dung trống");
            if (deThi.KieuDe == LoaiDeThi.TracNghiem && cauHoi.KieuCauHoi != LoaiCauHoi.TracNghiem)
                dinhDangLoi.Add($"Câu {cauHoi.ThuTu}: đề trắc nghiệm chỉ gồm câu trắc nghiệm");
            if (deThi.KieuDe == LoaiDeThi.TuLuan && cauHoi.KieuCauHoi != LoaiCauHoi.TuLuan)
                dinhDangLoi.Add($"Câu {cauHoi.ThuTu}: đề tự luận chỉ gồm câu tự luận");
            if (cauHoi.KieuCauHoi == LoaiCauHoi.TuLuan && cauHoi.CacDapAn.Count > 0)
                dinhDangLoi.Add($"Câu {cauHoi.ThuTu}: câu tự luận không có đáp án");
            if (cauHoi.CacDapAn.Any(dapAn => string.IsNullOrWhiteSpace(dapAn.NoiDung)))
                dinhDangLoi.Add($"Câu {cauHoi.ThuTu}: có đáp án trống");
        }
        danhSach.Add(new MucKiemTra("Đúng định dạng", dinhDangLoi.Count == 0,
            dinhDangLoi.Count == 0 ? "Loại đề và loại câu hỏi hợp lệ" : string.Join("; ", dinhDangLoi)));

        // 4. Đúng cấu trúc: dùng lại hàm kiểm tra nội dung đã có
        var loiCauTruc = KiemTraNoiDung(deThi);
        danhSach.Add(new MucKiemTra("Đúng cấu trúc", loiCauTruc.Count == 0,
            loiCauTruc.Count == 0 ? "Có câu hỏi, đáp án đúng, tổng điểm khớp" : string.Join("; ", loiCauTruc)));

        return danhSach;
    }
}