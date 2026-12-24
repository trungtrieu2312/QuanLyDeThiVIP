using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController]
[Route("api/auth")]
public class XacThucController(XacThucBLL xacThucBLL) : ApiCoSo
{
    [HttpPost("login")]
    [AllowAnonymous]
    public IActionResult DangNhap(YeuCauDangNhapDTO yeuCau) =>
        TraVe(xacThucBLL.DangNhap(yeuCau));

    [HttpPost("logout"), Authorize]
    public IActionResult DangXuat() =>
        TraVe(xacThucBLL.DangXuat());

    [HttpGet("me")]
    [Authorize]
    public IActionResult ThongTinCuaToi() =>
        TraVe(xacThucBLL.ThongTinCuaToi());

    [HttpPut("change-password")]
    [Authorize]
    public IActionResult DoiMatKhau(YeuCauDoiMatKhauDTO yeuCau) =>
        TraVe(xacThucBLL.DoiMatKhau(yeuCau));
}
