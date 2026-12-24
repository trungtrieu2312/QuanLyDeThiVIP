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

for (int lan = 0; lan < 100; lan++)
{
    var ds = Enumerable.Range(1, 12).Select(i => new CauHoiDTO
    {
        Id = i,
        NoiDung = "Câu " + i,
        KieuCauHoi = "MultipleChoice",
        Nhom = i is >= 2 and <= 4 ? 1 : i is >= 7 and <= 9 ? 2 : 0,
        TronNhom = i is >= 7 and <= 9,
        DoanChung = i is >= 2 and <= 4 ? "Đoạn A" : null
    }).ToList();
    var de = new DeThiDTO { TieuDe = "Nhóm", Ma = "N", CacCauHoi = ds };
    var map = TaoDeBLL.Tron(de, true, false, []);
    TaoDeBLL.ApDung(de, 101, map);
    foreach (var n in new[] { 1, 2 })
    {
        var nhom = de.CacCauHoi.Where(q => q.Nhom == n).ToArray();
        KiemTra(nhom.Length == 3 && nhom[2].ThuTu - nhom[0].ThuTu == 2, "Tách rời nhóm");
        if (n == 1) KiemTra(nhom.Select(q => q.Id).SequenceEqual(new[] { 2, 3, 4 }) && nhom[0].DoanChung == "Đoạn A", "Đảo sai nhóm");
    }
    de.CacCauHoi = ds;
    var khoa = TaoDeBLL.Tron(de, true, false, [8]);
    KiemTra(khoa.Skip(6).Take(3).Select(x => x.Cau).SequenceEqual(new[] { 6, 7, 8 }), "Khóa cả nhóm");
}
Console.WriteLine("OK: 100 lần trộn theo nhóm và giữ vị trí nhóm có câu khóa.");
