using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;

namespace QuanLyDeThiAPI.Controllers;

[ApiController]
[Route("api/departments")]
[Authorize]   // mọi người đã đăng nhập được xem; thêm/sửa chỉ Admin (đặt riêng từng hàm)
public class BoMonController : ControllerBase
{
    private readonly BoMonDAL _depts;
    private readonly NguoiDungDAL _users;

    public BoMonController(BoMonDAL depts, NguoiDungDAL users)
    {
        _depts = depts;
        _users = users;
    }

    [HttpGet]
    public IActionResult GetAll([FromQuery] bool onlyActive = false)
    {
        return Ok(_depts.LayTatCa(onlyActive));
    }

    [HttpGet("{id:int}")]
    public IActionResult GetById(int id)
    {
        var d = _depts.LayTheoId(id);
        return d == null ? NotFound(new { message = "Không tìm thấy bộ môn" }) : Ok(d);
    }

    [HttpPost]
    [Authorize(Roles = VaiTroHeThong.Admin)]
    public IActionResult Create(YeuCauBoMon req)
    {
        var code = req.Code.Trim().ToUpperInvariant();
        if (_depts.MaDaTonTai(code))
            return BadRequest(new { message = "Mã bộ môn đã tồn tại" });

        int id = _depts.Them(code, req.Name.Trim());
        return CreatedAtAction(nameof(GetById), new { id }, _depts.LayTheoId(id));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.Admin)]
    public IActionResult Update(int id, YeuCauBoMon req)
    {
        if (!_depts.TonTai(id)) return NotFound(new { message = "Không tìm thấy bộ môn" });

        var code = req.Code.Trim().ToUpperInvariant();
        if (_depts.MaDaTonTai(code, id))
            return BadRequest(new { message = "Mã bộ môn đã tồn tại" });

        _depts.Sua(id, code, req.Name.Trim());
        return Ok(_depts.LayTheoId(id));
    }

    // PUT /api/departments/1/active   body: { "isActive": false }
    [HttpPut("{id:int}/active")]
    [Authorize(Roles = VaiTroHeThong.Admin)]
    public IActionResult SetActive(int id, YeuCauKichHoat req)
    {
        if (!_depts.TonTai(id)) return NotFound(new { message = "Không tìm thấy bộ môn" });

        if (!req.IsActive && _depts.HasActiveSubjects(id))
            return BadRequest(new { message = "Bộ môn còn môn học đang hoạt động, hãy ẩn các môn học trước" });

        _depts.SetActive(id, req.IsActive);
        return Ok(new { message = req.IsActive ? "Đã kích hoạt bộ môn" : "Đã ẩn bộ môn" });
    }

    // PUT /api/departments/1/head   body: { "userId": 3 }  (userId = null để bỏ gán)
    [HttpPut("{id:int}/head")]
    [Authorize(Roles = VaiTroHeThong.Admin)]
    public IActionResult SetHead(int id, YeuCauDatTruongBoMon req)
    {
        if (!_depts.TonTai(id)) return NotFound(new { message = "Không tìm thấy bộ môn" });

        if (req.UserId.HasValue)
        {
            var user = _users.LayTheoId(req.UserId.Value);
            if (user == null)
                return BadRequest(new { message = "Người dùng không tồn tại" });
            if (user.RoleName != VaiTroHeThong.TruongBoMon)
                return BadRequest(new { message = "Người được gán phải có vai trò Trưởng bộ môn" });
            if (user.DepartmentId != id)
                return BadRequest(new { message = "Người này không thuộc bộ môn đang chọn" });
            if (user.IsLocked)
                return BadRequest(new { message = "Tài khoản này đang bị khóa" });
        }

        _depts.SetHead(id, req.UserId);
        return Ok(_depts.LayTheoId(id));
    }
}