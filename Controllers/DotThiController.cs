using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThiAPI.DTOs;
using QuanLyDeThiAPI.Models;
using QuanLyDeThiAPI.Repositories;

namespace QuanLyDeThiAPI.Controllers;

[ApiController]
[Route("api/exam-periods")]
[Authorize]
public class DotThiController : ControllerBase
{
    private readonly DotThiDAL _periods;

    public DotThiController(DotThiDAL periods)
    {
        _periods = periods;
    }

    // GET /api/exam-periods?onlyOpen=true
    [HttpGet]
    public IActionResult GetAll([FromQuery] bool onlyOpen = false)
    {
        return Ok(_periods.LayTatCa(onlyOpen));
    }

    [HttpGet("{id:int}")]
    public IActionResult GetById(int id)
    {
        var p = _periods.GetById(id);
        return p == null ? NotFound(new { message = "Không tìm thấy đợt thi" }) : Ok(p);
    }

    [HttpPost]
    [Authorize(Roles = VaiTroHeThong.Admin)]
    public IActionResult Create(YeuCauDotThi req)
    {
        var error = Validate(req);
        if (error != null) return BadRequest(new { message = error });

        int id = _periods.Insert(req.Name.Trim(), req.AcademicYear.Trim(), req.Semester, req.StartDate, req.EndDate);
        return CreatedAtAction(nameof(GetById), new { id }, _periods.GetById(id));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = VaiTroHeThong.Admin)]
    public IActionResult Update(int id, YeuCauDotThi req)
    {
        if (_periods.GetById(id) == null)
            return NotFound(new { message = "Không tìm thấy đợt thi" });

        var error = Validate(req);
        if (error != null) return BadRequest(new { message = error });

        _periods.Update(id, req.Name.Trim(), req.AcademicYear.Trim(), req.Semester, req.StartDate, req.EndDate);
        return Ok(_periods.GetById(id));
    }

    // PUT /api/exam-periods/1/close   body: { "isClosed": true }
    [HttpPut("{id:int}/close")]
    [Authorize(Roles = VaiTroHeThong.Admin)]
    public IActionResult Close(int id, YeuCauDongDotThi req)
    {
        if (_periods.GetById(id) == null)
            return NotFound(new { message = "Không tìm thấy đợt thi" });

        _periods.DatTrangThaiDong(id, req.IsClosed);
        return Ok(new { message = req.IsClosed ? "Đã đóng đợt thi" : "Đã mở lại đợt thi" });
    }

    private static string? Validate(YeuCauDotThi req)
    {
        // Năm học dạng 2026-2027: hai năm liên tiếp
        var m = Regex.Match(req.AcademicYear.Trim(), @"^(\d{4})-(\d{4})$");
        if (!m.Success || int.Parse(m.Groups[2].Value) != int.Parse(m.Groups[1].Value) + 1)
            return "Năm học phải có dạng 2026-2027 (hai năm liên tiếp)";

        if (req.StartDate.HasValue && req.EndDate.HasValue && req.EndDate < req.StartDate)
            return "Ngày kết thúc phải sau hoặc bằng ngày bắt đầu";

        return null;
    }
}