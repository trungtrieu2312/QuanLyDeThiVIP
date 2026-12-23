using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;
namespace QuanLyDeThiAPI.Services;

public class SoanDeService(MonHocRepository _monHoc, DotThiRepository _dotThi)
{
    // Kiểm tra dữ liệu gửi lên (khi lưu nháp chỉ kiểm tra "đúng dạng", việc "đủ điều kiện" để lúc gửi duyệt)
    public string? KiemTraYeuCau(YeuCauDeThi yeuCau, int maBoMonGiaoVien, int? maDotThiHienTai)
    {
        var monHoc = _monHoc.LayTheoId(yeuCau.MaMonHoc!.Value);
        if (monHoc == null || !monHoc.DangHoatDong)
            return "Môn học không tồn tại hoặc đã bị ẩn";
        if (monHoc.MaBoMon != maBoMonGiaoVien)
            return "Bạn chỉ được soạn đề cho môn học thuộc bộ môn của mình";

        if (yeuCau.MaDotThi.HasValue)
        {
            var dotThi = _dotThi.LayTheoId(yeuCau.MaDotThi.Value);
            if (dotThi == null) return "Đợt thi không tồn tại";
            if (dotThi.DaDong && dotThi.Id != maDotThiHienTai) return "Đợt thi đã đóng";
        }

        if (!LoaiDeThi.TatCa.Contains(yeuCau.KieuDe))
            return "Loại đề không hợp lệ (MultipleChoice, Essay hoặc Mixed)";

        var ds = yeuCau.CacCauHoi;
        if (ds.Where(q => q.Id > 0).GroupBy(q => q.Id).Any(gr => gr.Count() > 1))
            return "Mã câu hỏi bị lặp. Hãy tải lại đề.";
        foreach (var nhom in ds.Select((q, i) => (q, i)).Where(x => x.q.Nhom != 0).GroupBy(x => x.q.Nhom))
        {
            if (nhom.Key < 0 || nhom.Count() < 2 || nhom.Last().i - nhom.First().i + 1 != nhom.Count())
                return "Mỗi nhóm cần ít nhất hai câu liền nhau. Hãy chỉnh lại nhóm.";
            if (nhom.Select(x => (x.q.DoanChung, x.q.TronNhom)).Distinct().Count() != 1)
                return "Các câu trong nhóm cần chung đoạn dẫn và quy tắc trộn.";
        }
        long soByte = 0;
        for (int i = 0; i < yeuCau.CacCauHoi.Count; i++)
        {
            var cauHoi = yeuCau.CacCauHoi[i];
            if (cauHoi.Nhom == 0) { cauHoi.DoanChung = null; cauHoi.TronNhom = false; }
            if (cauHoi.DoanChung?.Length > 8000) return "Đoạn dẫn tối đa 8.000 ký tự.";
            soByte += System.Text.Encoding.UTF8.GetByteCount(cauHoi.DoanChung ?? "");
            int soThuTu = i + 1;
            foreach (var chu in cauHoi.CacDapAn.Select(a => a.NoiDung).Prepend(cauHoi.NoiDung))
            {
                var noiDung = chu.Trim();
                soByte += System.Text.Encoding.UTF8.GetByteCount(noiDung);
                if (soByte > 3 * 1024 * 1024) return "Nội dung cả đề vượt 3 MB. Vui lòng giảm kích thước ảnh.";
                if (!NoiDungDe.HopLe(noiDung)) return $"Câu {soThuTu}: nội dung hoặc hình ảnh không hợp lệ.";
            }

            if (!LoaiCauHoi.TatCa.Contains(cauHoi.KieuCauHoi))
                return $"Câu {soThuTu}: loại câu hỏi không hợp lệ (MultipleChoice hoặc Essay)";
            if (!DoKho.TatCa.Contains(cauHoi.DoKho))
                return $"Câu {soThuTu}: độ khó không hợp lệ (Easy, Medium hoặc Hard)";
            if (yeuCau.KieuDe == LoaiDeThi.TracNghiem && cauHoi.KieuCauHoi != LoaiCauHoi.TracNghiem)
                return $"Câu {soThuTu}: đề trắc nghiệm chỉ gồm câu trắc nghiệm";
            if (yeuCau.KieuDe == LoaiDeThi.TuLuan && cauHoi.KieuCauHoi != LoaiCauHoi.TuLuan)
                return $"Câu {soThuTu}: đề tự luận chỉ gồm câu tự luận";
            if (cauHoi.KieuCauHoi == LoaiCauHoi.TuLuan && cauHoi.CacDapAn.Count > 0)
                return $"Câu {soThuTu}: câu tự luận không có đáp án";
            if (cauHoi.CacDapAn.Count > 6)
                return $"Câu {soThuTu}: tối đa 6 đáp án";
        }

        return null;
    }

    // Đổi dữ liệu gửi lên thành Model (OrderNo và Label do Repository đánh số)
    public static List<CauHoi> TaoCauHoi(YeuCauDeThi yeuCau)
    {
        return yeuCau.CacCauHoi.Select(cauHoi => new CauHoi
        {
            Id = cauHoi.Id,
            Nguon = cauHoi.Nguon,
            KhoaTron = cauHoi.KhoaTron,
            Nhom = cauHoi.Nhom,
            DoanChung = cauHoi.DoanChung,
            TronNhom = cauHoi.TronNhom,
            NoiDung = cauHoi.NoiDung.Trim(),
            KieuCauHoi = cauHoi.KieuCauHoi,
            DoKho = cauHoi.DoKho,
            Diem = cauHoi.Diem,
            CacDapAn = cauHoi.CacDapAn.Select(dapAn => new DapAn
            {
                Id = dapAn.Id,
                NoiDung = dapAn.NoiDung.Trim(),
                Dung = dapAn.Dung
            }).ToList()
        }).ToList();
    }
}
