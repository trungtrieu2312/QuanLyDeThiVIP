using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController]
[Route("api/printing")]
[Authorize(Roles = VaiTroHeThong.KhaoThi)]   // cả controller chỉ Khảo thí được vào
public class InAnController(InAnService service) : ApiCoSo
{
    [HttpGet]
    public IActionResult TimKiem([FromQuery(Name = "keyword")] string? tuKhoa, [FromQuery(Name = "subjectId")] int? maMonHoc,
        [FromQuery(Name = "examPeriodId")] int? maDotThi, [FromQuery(Name = "status")] string? trangThai,
        string? namHoc, int? hocKy, int? maKhoa, int? maBoMon, int? giaoVien) =>
        TraVe(service.TimKiem(tuKhoa, maMonHoc, maDotThi, trangThai, namHoc, hocKy, maKhoa, maBoMon, giaoVien));

    [HttpGet("{id:int}")]
    public IActionResult LayTheoId(int id) =>
        TraVe(service.LayTheoId(id));

    [HttpGet("{id:int}/history")]
    public IActionResult LayLichSu(int id) =>
        TraVe(service.LayLichSu(id));

    [HttpPost("{id:int}/validate")]
    public IActionResult KiemTra(int id) =>
        TraVe(service.KiemTra(id));

    [HttpPost("{id:int}/ready")]
    public IActionResult XacNhanSanSang(int id) =>
        TraVe(service.XacNhanSanSang(id));

    [HttpGet("{id:int}/pdf")]
    public async Task<IActionResult> LayPdf(int id, [FromQuery(Name = "copies")] int soBan = 1, [FromQuery(Name = "outputType")] string loaiDauRa = "PDF", string? lyDo = null, int? ma = null) =>
        TraVe(await service.LayPdf(id, soBan, loaiDauRa, lyDo, ma, HttpContext.RequestAborted));
}
