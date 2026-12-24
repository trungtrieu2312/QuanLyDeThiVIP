using System.Text.Json;

namespace QuanLyDeThiVIP.BLL;

public class MaTranBLL(NganHangCauHoiDAL nganHangCauHoiDAL, NganHangCauHoiBLL nganHangCauHoiBLL)
{
    private static void KiemTra(YeuCauMaTranDTO m)
    {
        if (m.Dong.Count is 0 or > 200 || m.Dong.Any(o => o.So is < 1 or > 500 || o.DoKho is not ("Easy" or "Medium" or "Hard")
            || o.Loai is not ("MultipleChoice" or "Essay") || o.Diem is <= 0 or > 100 || decimal.Round(o.Diem, 2) != o.Diem)
            || m.Dong.Sum(o => o.So) > 500 || m.Dong.Sum(o => o.So * o.Diem) > 999)
            throw new LoiNghiepVu("Kiểm tra loại câu, số câu (tối đa 500), độ khó và tổng điểm (tối đa 999).");
    }

    public int LuuChuan(int mon, YeuCauMaTranDTO m)
    {
        nganHangCauHoiBLL.KiemTra(mon);
        KiemTra(m);
        if (m.Ten.Trim().Length is 0 or > 150 || m.Id < 0 || m.Lan < 0)
            throw new LoiNghiepVu("Nhập tên ma trận tối đa 150 ký tự.");
        return nganHangCauHoiDAL.LuuChuan(mon, m);
    }

    public List<YeuCauCauHoiDTO> Tao(int mon, YeuCauMaTranDTO m)
    {
        nganHangCauHoiBLL.KiemTra(mon);
        if (m.Luu) throw new LoiNghiepVu("Chỉ trưởng bộ môn được lưu ma trận chuẩn.", 403);
        KiemTra(m);
        var boQua = (m.LoaiTru ?? []).ToHashSet();
        var ungVien = nganHangCauHoiDAL.UngVien(mon);
        var lan = ungVien.ToDictionary(x => (int)x["id"]!, x => Convert.ToInt32(x["lan"]));
        var pool = ungVien.Where(x => !boQua.Contains((int)x["id"]!))
            .GroupBy(x => ((int)x["chuong"]!, (string)x["do_kho"]!, (string)x["loai"]!))
            .ToDictionary(g => g.Key, g => { var ids = g.Select(x => (int)x["id"]!).ToArray(); Random.Shared.Shuffle(ids); return new Queue<int>(ids); });
        var chon = new List<(int Id, decimal Diem)>();
        foreach (var o in m.Dong)
        {
            pool.TryGetValue((o.Chuong, o.DoKho, o.Loai), out var tap);
            var doKho = o.DoKho switch { "Easy" => "Dễ", "Medium" => "Trung bình", _ => "Khó" };
            if ((tap?.Count ?? 0) < o.So) throw new LoiNghiepVu($"Chương #{o.Chuong}, độ khó {doKho} thiếu {o.So - (tap?.Count ?? 0)} câu sau khi loại trùng.");
            for (int i = 0; i < o.So; i++) chon.Add((tap!.Dequeue(), o.Diem));
        }
        var ds = nganHangCauHoiDAL.Chon(mon, chon.Select(x => x.Id).ToArray(), lan);
        for (int i = 0; i < ds.Count; i++) ds[i].Diem = chon[i].Diem;
        return ds;
    }
}
