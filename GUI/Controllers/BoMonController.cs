using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController]
[Route("api/departments")]
[Authorize]   // mọi người đã đăng nhập được xem; thêm/sửa chỉ Admin (đặt riêng từng hàm)
public class BoMonController(BoMonService service) : ApiCoSo
{
    [HttpGet]
    public IActionResult LayTatCa([FromQuery(Name = "onlyActive")] bool chiHoatDong = false) =>
        TraVe(service.LayTatCa(chiHoatDong));

    [HttpGet("{id:int}")]
    public IActionResult LayTheoId(int id) =>
        TraVe(service.LayTheoId(id));

    [HttpPost]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult Tao(YeuCauBoMon yeuCau) =>
        TraVe(service.Tao(yeuCau));

    [HttpPut("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult CapNhat(int id, YeuCauBoMon yeuCau) =>
        TraVe(service.CapNhat(id, yeuCau));

    [HttpPut("{id:int}/active")]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult DatHoatDong(int id, YeuCauKichHoat yeuCau) =>
        TraVe(service.DatHoatDong(id, yeuCau));

    [HttpPut("{id:int}/head")]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult DatTruongBoMon(int id, YeuCauDatTruongBoMon yeuCau) =>
        TraVe(service.DatTruongBoMon(id, yeuCau));
}
