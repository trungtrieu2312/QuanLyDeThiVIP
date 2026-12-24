using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThiVIP.GUI.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = VaiTroHeThong.QuanTriVien)]   // cả controller chỉ Admin được vào
public class QuanTriController(QuanTriBLL quanTriBLL) : ApiCoSo
{
    [HttpGet("exams")]
    public IActionResult LayDanhSachDeThi([FromQuery(Name = "keyword")] string? tuKhoa, [FromQuery(Name = "subjectId")] int? maMonHoc,
        [FromQuery(Name = "examPeriodId")] int? maDotThi, [FromQuery(Name = "status")] string? trangThai,
        [FromQuery(Name = "departmentId")] int? maBoMon, [FromQuery(Name = "createdBy")] int? nguoiTao) =>
        TraVe(quanTriBLL.LayDanhSachDeThi(tuKhoa, maMonHoc, maDotThi, trangThai, maBoMon, nguoiTao));

    [HttpGet("exams/{id:int}")]
    public IActionResult LayDeThi(int id) =>
        TraVe(quanTriBLL.LayDeThi(id));

    [HttpGet("exams/{id:int}/history")]
    public IActionResult LayLichSuDeThi(int id) =>
        TraVe(quanTriBLL.LayLichSuDeThi(id));

    [HttpGet("history")]
    public IActionResult LayLichSu([FromQuery(Name = "examId")] int? maDeThi, [FromQuery(Name = "userId")] int? maNguoiDung,
        [FromQuery(Name = "action")] string? hanhDong, [FromQuery(Name = "status")] string? trangThai,
        [FromQuery(Name = "from")] DateTime? tu, [FromQuery(Name = "to")] DateTime? den,
        [FromQuery(Name = "page")] int trang = 1, [FromQuery(Name = "pageSize")] int kichThuocTrang = 20) =>
        TraVe(quanTriBLL.LayLichSu(maDeThi, maNguoiDung, hanhDong, trangThai, tu, den, trang, kichThuocTrang));

    [HttpGet("logs")]
    public IActionResult LayNhatKy([FromQuery(Name = "userId")] int? maNguoiDung, [FromQuery(Name = "action")] string? hanhDong,
        [FromQuery(Name = "keyword")] string? tuKhoa, [FromQuery(Name = "from")] DateTime? tu, [FromQuery(Name = "to")] DateTime? den,
        [FromQuery(Name = "page")] int trang = 1, [FromQuery(Name = "pageSize")] int kichThuocTrang = 20, bool dangNhap = false, string? ketQua = null) =>
        TraVe(quanTriBLL.LayNhatKy(maNguoiDung, hanhDong, tuKhoa, tu, den, trang, kichThuocTrang, dangNhap, ketQua));

    [HttpGet("logs/actions")]
    public IActionResult LayHanhDongNhatKy() =>
        TraVe(quanTriBLL.LayHanhDongNhatKy());

    [HttpGet("stats")]
    public IActionResult LayThongKe() =>
        TraVe(quanTriBLL.LayThongKe());
}
