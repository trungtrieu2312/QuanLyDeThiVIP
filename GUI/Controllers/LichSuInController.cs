using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController, Route("api/lich-su-in"), Authorize(Roles = "Admin,KhaoThi")]
public class LichSuInController(LichSuInBLL lichSuInBLL) : ApiCoSo
{
    [HttpGet]
    public IActionResult TraCuu(string? tuKhoa, int trang = 1) =>
        TraVe(lichSuInBLL.TraCuu(tuKhoa, trang));
}
