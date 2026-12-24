using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController]
[Route("api/exam-periods")]
[Authorize]
public class DotThiController(DotThiBLL dotThiBLL) : ApiCoSo
{
    [HttpGet]
    public IActionResult LayTatCa([FromQuery(Name = "onlyOpen")] bool chiDangMo = false) =>
        TraVe(dotThiBLL.LayTatCa(chiDangMo));

    [HttpGet("{id:int}")]
    public IActionResult LayTheoId(int id) =>
        TraVe(dotThiBLL.LayTheoId(id));

    [HttpPost]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult Tao(YeuCauDotThiDTO yeuCau) =>
        TraVe(dotThiBLL.Tao(yeuCau));

    [HttpPut("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult CapNhat(int id, YeuCauDotThiDTO yeuCau) =>
        TraVe(dotThiBLL.CapNhat(id, yeuCau));

    [HttpPut("{id:int}/close")]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult Dong(int id, YeuCauDongDotThiDTO yeuCau) =>
        TraVe(dotThiBLL.Dong(id, yeuCau));
}
