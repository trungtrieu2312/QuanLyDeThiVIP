using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController]
[Route("api/reviews")]
[Authorize(Roles = VaiTroHeThong.TruongBoMon)]   // cả controller chỉ Trưởng bộ môn được vào
public class DuyetDeController(DuyetDeBLL duyetDeBLL) : ApiCoSo
{
    [HttpGet]
    public IActionResult LayTatCa([FromQuery(Name = "keyword")] string? tuKhoa, [FromQuery(Name = "subjectId")] int? maMonHoc,
        [FromQuery(Name = "examPeriodId")] int? maDotThi, [FromQuery(Name = "status")] string? trangThai) =>
        TraVe(duyetDeBLL.LayTatCa(tuKhoa, maMonHoc, maDotThi, trangThai));

    [HttpGet("{id:int}")]
    public IActionResult LayTheoId(int id) =>
        TraVe(duyetDeBLL.LayTheoId(id));

    [HttpGet("{id:int}/history")]
    public IActionResult LayLichSuDeThi(int id) =>
        TraVe(duyetDeBLL.LayLichSuDeThi(id));

    [HttpGet("history")]
    public IActionResult LayDaXuLy() =>
        TraVe(duyetDeBLL.LayDaXuLy());

    [HttpPost("{id:int}/approve")]
    public IActionResult Duyet(int id, YeuCauDuyetDTO yeuCau) =>
        TraVe(duyetDeBLL.Duyet(id, yeuCau));

    [HttpPost("{id:int}/reject")]
    public IActionResult TuChoi(int id, YeuCauTuChoiDTO yeuCau) =>
        TraVe(duyetDeBLL.TuChoi(id, yeuCau));
}
