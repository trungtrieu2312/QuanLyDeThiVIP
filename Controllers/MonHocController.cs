using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;

namespace QuanLyDeThiAPI.Controllers;

[ApiController]
[Route("api/subjects")]
[Authorize]
public class MonHocController : ControllerBase
{
    private readonly MonHocDAL _subjects;
    private readonly BoMonDAL _depts;

    public MonHocController(MonHocDAL subjects, BoMonDAL depts)
    {
        _subjects = subjects;
        _depts = depts;
    }

    // GET /api/subjects?departmentId=1&onlyActive=true&keyword=lap
    [HttpGet]
    public IActionResult GetAll([FromQuery] int? departmentId, [FromQuery] bool onlyActive = false, [FromQuery] string? keyword = null)
    {
        return Ok(_subjects.GetAll(departmentId, onlyActive, keyword));
    }

    [HttpGet("{id:int}")]
    public IActionResult GetById(int id)
    {
        var s = _subjects.GetById(id);
        return s == null ? NotFound(new { message = "Không tìm thấy môn học" }) : Ok(s);
    }

    [HttpPost]
    [Authorize(Roles = VaiTroHeThong.Admin)]
    public IActionResult Create(YeuCauMonHoc req)
    {
        var code = req.Code.Trim().ToUpperInvariant();
        if (_subjects.CodeExists(code))
            return BadRequest(new { message = "Mã môn học đã tồn tại" });
        if (!_depts.TonTai(req.DepartmentId!.Value))
            return BadRequest(new { message = "Bộ môn không tồn tại" });

        int id = _subjects.Insert(code, req.Name.Trim(), req.DepartmentId.Value);
        return CreatedAtAction(nameof(GetById), new { id }, _subjects.GetById(id));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.Admin)]
    public IActionResult Update(int id, YeuCauMonHoc req)
    {
        if (_subjects.GetById(id) == null)
            return NotFound(new { message = "Không tìm thấy môn học" });

        var code = req.Code.Trim().ToUpperInvariant();
        if (_subjects.CodeExists(code, id))
            return BadRequest(new { message = "Mã môn học đã tồn tại" });
        if (!_depts.TonTai(req.DepartmentId!.Value))
            return BadRequest(new { message = "Bộ môn không tồn tại" });

        _subjects.Update(id, code, req.Name.Trim(), req.DepartmentId.Value);
        return Ok(_subjects.GetById(id));
    }

    [HttpPut("{id:int}/active")]
    [Authorize(Roles = VaiTroHeThong.Admin)]
    public IActionResult SetActive(int id, YeuCauKichHoat req)
    {
        if (_subjects.GetById(id) == null)
            return NotFound(new { message = "Không tìm thấy môn học" });

        _subjects.SetActive(id, req.IsActive);
        return Ok(new { message = req.IsActive ? "Đã kích hoạt môn học" : "Đã ẩn môn học" });
    }
}