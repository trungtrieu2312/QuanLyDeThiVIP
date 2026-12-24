using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController]
[Route("api/departments")]
[Authorize]   // mọi người đã đăng nhập được xem; thêm/sửa chỉ Admin (đặt riêng từng hàm)
public class BoMonController(BoMonBLL boMonBLL) : ApiCoSo
{
    [HttpGet]
    public IActionResult LayTatCa([FromQuery(Name = "onlyActive")] bool chiHoatDong = false) =>
        TraVe(boMonBLL.LayTatCa(chiHoatDong));

    [HttpGet("{id:int}")]
    public IActionResult LayTheoId(int id) =>
        TraVe(boMonBLL.LayTheoId(id));

    [HttpPost]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult Tao(YeuCauBoMonDTO yeuCau) =>
        TraVe(boMonBLL.Tao(yeuCau));

    [HttpPut("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult CapNhat(int id, YeuCauBoMonDTO yeuCau) =>
        TraVe(boMonBLL.CapNhat(id, yeuCau));

    [HttpPut("{id:int}/active")]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult DatHoatDong(int id, YeuCauKichHoatDTO yeuCau) =>
        TraVe(boMonBLL.DatHoatDong(id, yeuCau));

    [HttpPut("{id:int}/head")]
    [Authorize(Roles = VaiTroHeThong.QuanTriVien)]
    public IActionResult DatTruongBoMon(int id, YeuCauDatTruongBoMonDTO yeuCau) =>
        TraVe(boMonBLL.DatTruongBoMon(id, yeuCau));
}
