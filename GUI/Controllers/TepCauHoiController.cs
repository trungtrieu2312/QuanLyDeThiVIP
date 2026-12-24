using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController, Authorize(Roles = VaiTroHeThong.GiaoVien), Route("api/tep-cau-hoi")]
public class TepCauHoiController : ControllerBase
{
    [HttpGet("mau")]
    public IActionResult Mau(bool word = false)
    {
        return File(TepCauHoiBLL.Tao(word), word ? "application/vnd.openxmlformats-officedocument.wordprocessingml.document" : TepCauHoiBLL.Excel, word ? "mau.docx" : "mau.xlsx");
    }

    [HttpPost("doc"), RequestSizeLimit(9000000)]
    public IActionResult Doc(IFormFile file)
    {
        try { return Ok(TepCauHoiBLL.Doc(new TepNhapDTO(file.FileName, file.Length, file.OpenReadStream))); }
        catch (InvalidDataException e) { return BadRequest(new { message = e.Message }); }
        catch (Exception) { return BadRequest(new { message = "Không đọc được tài liệu. Kiểm tra định dạng và mẫu." }); }
    }
}
