using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController]
[Route("api/exam-periods")]
[Authorize]
public class DotThiController(DotThiService service) : ApiCoSo
{
    [HttpGet]
    public IActionResult LayTatCa([FromQuery(Name = "onlyOpen")] bool chiDangMo = false) =>
        TraVe(service.LayTatCa(chiDangMo));

    [HttpGet("{id:int}")]
    public IActionResult LayTheoId(int id) =>
        TraVe(service.LayTheoId(id));

    [HttpPost]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult Tao(YeuCauDotThi yeuCau) =>
        TraVe(service.Tao(yeuCau));

    [HttpPut("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult CapNhat(int id, YeuCauDotThi yeuCau) =>
        TraVe(service.CapNhat(id, yeuCau));

    [HttpPut("{id:int}/close")]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult Dong(int id, YeuCauDongDotThi yeuCau) =>
        TraVe(service.Dong(id, yeuCau));
}
