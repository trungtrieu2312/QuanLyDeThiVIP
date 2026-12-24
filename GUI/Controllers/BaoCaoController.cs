using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ServiceFilter(typeof(BoLocPhanQuyen)), ApiController, Authorize(Roles = "Admin,TruongBoMon,GiaoVien,KhaoThi"), Route("api/bao-cao")]
public class BaoCaoController(BaoCaoBLL baoCaoBLL) : ControllerBase
{
    [HttpGet("loc")]
    public IActionResult Loc() => Ok(baoCaoBLL.Loc());
    [HttpPost, Authorize(Roles = "TruongBoMon")]
    public IActionResult PhanCong(YeuCauPhanCongDTO g) { baoCaoBLL.Giao(g); return Ok(); }
    [HttpGet]
    public IActionResult BaoCao(int mon = 0, int dot = 0, int gv = 0, bool excel = false, int bm = 0, int khoa = 0)
    {
        var data = baoCaoBLL.Lay(mon, dot, gv, bm, khoa);
        return excel ? File(baoCaoBLL.Excel(data), TepCauHoiBLL.Excel, "Bao-cao.xlsx") : Ok(data);
    }
}
