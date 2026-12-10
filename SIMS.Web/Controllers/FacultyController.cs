using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using System.Security.Claims;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Faculty")]
public class FacultyController : Controller
{
    private readonly IFacultyService _facultyService;

    public FacultyController(IFacultyService facultyService)
    {
        _facultyService = facultyService;
    }

    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    // ===== Các lớp đang dạy =====
    public async Task<IActionResult> Index(Guid? semesterId, string? search)
    {
        var userId = CurrentUserId;
        if (userId == null) return Unauthorized();

        var model = await _facultyService.GetTeachingClassesAsync(userId, semesterId, search);

        ViewBag.Semesters = new SelectList(await _facultyService.GetSemestersAsync(), "Id", "Name", model.SemesterId);
        ViewBag.Search = search;
        return View(model);
    }

    // ===== Danh sách lớp và nhập điểm =====
    public async Task<IActionResult> CourseGrades(Guid id, Guid? semesterId, string? search, string? status)
    {
        var userId = CurrentUserId;
        if (userId == null) return Unauthorized();

        var filter = new ClassFilter { SemesterId = semesterId, Search = search, Status = status };
        var model = await _facultyService.GetClassDetailAsync(userId, id, filter);

        // Không tồn tại hoặc không phải môn của giảng viên này
        if (model == null) return NotFound();

        ViewBag.Semesters = new SelectList(await _facultyService.GetSemestersAsync(), "Id", "Name", model.SemesterId);
        ViewBag.Search = search;
        ViewBag.Status = status;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveGrades(Guid courseId, Guid semesterId, List<GradeInputDto> grades)
    {
        var userId = CurrentUserId;
        if (userId == null) return Unauthorized();

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Không thể lưu điểm. Điểm phải nằm trong khoảng từ 0 đến 10.";
        }
        else
        {
            var (success, error) = await _facultyService.SaveGradesAsync(userId, courseId, semesterId, grades);
            if (success)
                TempData["SuccessMessage"] = "Đã lưu điểm thành công!";
            else
                TempData["ErrorMessage"] = error ?? "Không thể lưu điểm.";
        }

        return RedirectToAction(nameof(CourseGrades), new { id = courseId, semesterId });
    }
}