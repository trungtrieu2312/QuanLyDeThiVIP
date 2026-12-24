using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController]
[Route("api/auth")]
public class XacThucController(XacThucService service) : ApiCoSo
{
    [HttpPost("login")]
    [AllowAnonymous]
    public IActionResult DangNhap(YeuCauDangNhap yeuCau) =>
        TraVe(service.DangNhap(yeuCau));

    [HttpPost("logout"), Authorize]
    public IActionResult DangXuat() =>
        TraVe(service.DangXuat());

    [HttpGet("me")]
    [Authorize]
    public IActionResult ThongTinCuaToi() =>
        TraVe(service.ThongTinCuaToi());

    [HttpPut("change-password")]
    [Authorize]
    public IActionResult DoiMatKhau(YeuCauDoiMatKhau yeuCau) =>
        TraVe(service.DoiMatKhau(yeuCau));
}
