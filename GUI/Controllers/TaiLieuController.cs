using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController, Route("api/tai-lieu"), Authorize(Roles = "GiaoVien,TruongBoMon,KhaoThi")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class TaiLieuController(TaiLieuBLL taiLieuBLL) : ApiCoSo
{
    [HttpPost, Authorize(Roles = VaiTroHeThong.GiaoVien), RequestSizeLimit(43_000_000)]
    public async Task<IActionResult> TaiLen([FromForm] BieuMauPdf mau) =>
        TraVe(await taiLieuBLL.TaiLen(mau.ChuyenDoi()));

    [HttpGet("{id:int}")]
    public IActionResult DanhSach(int id) =>
        TraVe(taiLieuBLL.DanhSach(id));

    [HttpGet("{id:int}/{ban:int}")]
    public IActionResult Xem(int id, int ban, bool dapAn = false) =>
        TraVe(taiLieuBLL.Xem(id, ban, dapAn));
}
