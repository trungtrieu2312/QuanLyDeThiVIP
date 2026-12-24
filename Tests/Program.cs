using QuanLyDeThiVIP.DTO;
using QuanLyDeThiVIP.BLL;


static void KiemTra(bool ok, string ten)
{
    if (!ok) throw new Exception(ten);
}

foreach (bool nganHang in new[] { false, true })
foreach (string[] chuong in new[] { Array.Empty<string>(), new[] { "Chương 1" } })
foreach (bool word in new[] { false, true })
{
    var file = TepCauHoiBLL.Tao(word, chuong, nganHang);
    using var stream = new MemoryStream(file);
    var rows = TepCauHoiBLL.Doc(new TepNhapDTO(word ? "test.docx" : "test.xlsx", file.Length, () => stream), nganHang);
    KiemTra(rows.Length == 2, "Đọc lại mẫu Word/Excel");
    KiemTra(rows.All(x => x.Loi == null), "Mẫu có câu không hợp lệ");
    KiemTra(rows[1].Cau.KieuCauHoi == "Essay" && rows[1].Cau.Diem == (nganHang ? 1 : 2) && rows[1].Cau.DoKho == "Medium", "Sai câu tự luận");
    KiemTra(rows[0].Cau.Diem == (nganHang ? 1 : 0.5m) && rows[0].Cau.CacDapAn[2].Dung, "Sai điểm hoặc đáp án");
}

for (int lan = 0; lan < 100; lan++)
{
    var de = new DeThiDTO
    {
        TieuDe = "Mẫu",
        Ma = "TEST",
        CacCauHoi = Enumerable.Range(1, 10).Select(i => new CauHoiDTO
        {
            Id = i,
            NoiDung = "Câu " + i,
            KieuCauHoi = i == 6 ? "Essay" : "MultipleChoice",
            CacDapAn = i == 6 ? [] : Enumerable.Range(1, 4).Select(j => new DapAnDTO { Id = j, Dung = j == 2, NoiDung = "Lựa chọn " + j }).ToList()
        }).ToList()
    };
    var map = TaoDeBLL.Tron(de, true, true, [3]);
    TaoDeBLL.ApDung(de, 101, map);
    KiemTra(de.CacCauHoi.Select(q => q.Id).Distinct().Count() == 10, "Câu trùng");
    KiemTra(de.CacCauHoi[2].Id == 3 && de.CacCauHoi[5].Id == 6, "Câu khóa bị đổi");
    KiemTra(de.CacCauHoi[2].CacDapAn[1].Dung, "Đáp án bị khóa");
    foreach (var q in de.CacCauHoi.Where(x => x.Id != 6))
    {
        KiemTra(q.CacDapAn.Single(a => a.Dung).Id == 2, "Sai đáp án đúng");
        KiemTra(string.Concat(q.CacDapAn.Select(a => a.Nhan)) == "ABCD", "Sai nhãn");
    }
}
Console.WriteLine("OK: nhập hai mẫu, 100 lần trộn, giữ câu khóa, đáp án và câu tự luận.");

foreach (int so in new[] { 2, 3, 4, 5, 6 })
{
    var cau = new YeuCauCauHoiDTO
    {
        NoiDung = "Câu thử",
        CacDapAn = Enumerable.Range(1, so).Select(i => new YeuCauDapAnDTO { NoiDung = $"Đáp án {i}", Dung = i == so }).ToList()
    };
    KiemTra((TaoDeBLL.Loi(cau) == null) == (so <= 4), "Giới hạn 4 đáp án");
}
Console.WriteLine("OK: chỉ chấp nhận 2–4 lựa chọn.");
