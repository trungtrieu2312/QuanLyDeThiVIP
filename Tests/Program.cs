using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Services;
using Microsoft.AspNetCore.Http;

static void KiemTra(bool ok,string ten)
{
    if(!ok) throw new Exception(ten);
}

foreach(bool word in new[]{false,true})
{
    var file=TepCauHoiService.Tao(word,new[]{"Chương 1"});
    using var stream=new MemoryStream(file);
    var rows=TepCauHoiService.Doc(new FormFile(stream,0,file.Length,"file",word?"test.docx":"test.xlsx"));
    KiemTra(rows.Length==(word?2:1),"Đọc lại mẫu Word/Excel");
}

for(int lan=0;lan<100;lan++)
{
    var de=new DeThi{TieuDe="Mẫu",Ma="TEST",CacCauHoi=Enumerable.Range(1,10).Select(i=>new CauHoi{
        Id=i,NoiDung="Câu "+i,KieuCauHoi=i==6?"Essay":"MultipleChoice",
        CacDapAn=i==6?[]:Enumerable.Range(1,4).Select(j=>new DapAn{Id=j,Dung=j==2,NoiDung="Lựa chọn "+j}).ToList()
    }).ToList()};
    var map=TaoDeService.Tron(de,true,true,[3]);
    TaoDeService.ApDung(de,101,map);
    KiemTra(de.CacCauHoi.Select(q=>q.Id).Distinct().Count()==10,"Câu trùng");
    KiemTra(de.CacCauHoi[2].Id==3&&de.CacCauHoi[5].Id==6,"Câu khóa bị đổi");
    KiemTra(de.CacCauHoi[2].CacDapAn[1].Dung,"Đáp án bị khóa");
    foreach(var q in de.CacCauHoi.Where(x=>x.Id!=6))
    {
        KiemTra(q.CacDapAn.Single(a=>a.Dung).Id==2,"Sai đáp án đúng");
        KiemTra(string.Concat(q.CacDapAn.Select(a=>a.Nhan))=="ABCD","Sai nhãn");
    }
}
Console.WriteLine("OK: nhập hai mẫu, 100 lần trộn, giữ câu khóa, đáp án và câu tự luận.");
