using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

public abstract class ApiCoSo : ControllerBase
{
    protected IActionResult TraVe(KetQua kq)
    {
        var data = kq.DuLieu;
        switch (kq.TrangThai)
        {
            case TrangThaiXuLy.ThanhCong: return data == null ? Ok() : Ok(data);
            case TrangThaiXuLy.DaTao:
                HttpContext.Items["MaDoiTuong"] = kq.Id;
                return CreatedAtAction("LayTheoId", new { id = kq.Id }, data);
            case TrangThaiXuLy.KhongNoiDung: return NoContent();
            case TrangThaiXuLy.KhongHopLe: return data == null ? BadRequest() : BadRequest(data);
            case TrangThaiXuLy.ChuaDangNhap: return data == null ? Unauthorized() : Unauthorized(data);
            case TrangThaiXuLy.TuChoi: return data == null ? Forbid() : StatusCode(403, data);
            case TrangThaiXuLy.KhongTimThay: return data == null ? NotFound() : NotFound(data);
            case TrangThaiXuLy.XungDot: return Conflict(data);
            case TrangThaiXuLy.Tep when data is TepPdf tep:
                Response.Headers.CacheControl = "private, no-store";
                Response.Headers["X-Content-Type-Options"] = "nosniff";
                if (tep.XemTrucTiep) Response.Headers.ContentDisposition = $"inline; filename=\"{tep.TenTep}\"";
                return File(tep.DuLieu, "application/pdf", tep.XemTrucTiep ? null : tep.TenTep);
            default: return StatusCode(500, data);
        }
    }
}
