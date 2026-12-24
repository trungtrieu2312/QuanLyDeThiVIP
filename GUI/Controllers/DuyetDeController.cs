using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController]
[Route("api/reviews")]
[Authorize(Roles = VaiTroHeThong.TruongBoMon)]   // cả controller chỉ Trưởng bộ môn được vào
public class DuyetDeController(DuyetDeService service) : ApiCoSo
{
    [HttpGet]
    public IActionResult LayTatCa([FromQuery(Name = "keyword")] string? tuKhoa, [FromQuery(Name = "subjectId")] int? maMonHoc,
        [FromQuery(Name = "examPeriodId")] int? maDotThi, [FromQuery(Name = "status")] string? trangThai) =>
        TraVe(service.LayTatCa(tuKhoa, maMonHoc, maDotThi, trangThai));

    [HttpGet("{id:int}")]
    public IActionResult LayTheoId(int id) =>
        TraVe(service.LayTheoId(id));

    [HttpGet("{id:int}/history")]
    public IActionResult LayLichSuDeThi(int id) =>
        TraVe(service.LayLichSuDeThi(id));

    [HttpGet("history")]
    public IActionResult LayDaXuLy() =>
        TraVe(service.LayDaXuLy());

    [HttpPost("{id:int}/approve")]
    public IActionResult Duyet(int id, YeuCauDuyet yeuCau) =>
        TraVe(service.Duyet(id, yeuCau));

    [HttpPost("{id:int}/reject")]
    public IActionResult TuChoi(int id, YeuCauTuChoi yeuCau) =>
        TraVe(service.TuChoi(id, yeuCau));
}
