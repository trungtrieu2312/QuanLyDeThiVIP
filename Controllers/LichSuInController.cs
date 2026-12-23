using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.Repositories;

namespace QuanLyDeThiAPI.Controllers;

[ApiController, Route("api/lich-su-in"), Authorize(Roles = "Admin,KhaoThi")]
public class LichSuInController(DeThiRepository deThi) : ControllerBase
{
    [HttpGet]
    public IActionResult TraCuu(string? tuKhoa, int trang = 1)
    {
        if (trang is < 1 or > 1000000) return BadRequest();
        return Ok(deThi.LichSuIn(tuKhoa?.Trim() ?? "", trang));
    }
}
