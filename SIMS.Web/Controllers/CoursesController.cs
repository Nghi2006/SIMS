using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Web.Models;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class CoursesController : Controller
{
    private readonly ICourseService _courseService;

    public CoursesController(ICourseService courseService)
    {
        _courseService = courseService;
    }

    // ===== Danh sách có bộ lọc và phân trang =====
    public async Task<IActionResult> Index([FromQuery] CourseFilter filter)
    {
        filter.Page = Math.Max(filter.Page, 1);

        var result = await _courseService.GetCoursesAsync(filter);

        // Nếu số trang vượt quá trang cuối (ví dụ sau khi lọc) thì lùi về trang cuối
        if (result.TotalPages > 0 && filter.Page > result.TotalPages)
        {
            filter.Page = result.TotalPages;
            result = await _courseService.GetCoursesAsync(filter);
        }

        var model = new CourseListViewModel
        {
            Filter = filter,
            Result = result,
            Departments = new SelectList(await _courseService.GetDepartmentsAsync(), "Id", "Name", filter.DepartmentId),
            Faculties = await BuildFacultySelectListAsync(filter.FacultyId)
        };

        return View(model);
    }

    public async Task<IActionResult> Create()
    {
        await LoadDropdownsAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateCourseDto model)
    {
        if (ModelState.IsValid)
        {
            var created = await _courseService.CreateCourseAsync(model);
            if (created)
            {
                TempData["SuccessMessage"] = "Đã tạo môn học thành công!";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(nameof(model.Code), "Không thể lưu môn học. Mã môn có thể đã tồn tại.");
        }

        await LoadDropdownsAsync(model.DepartmentId, model.AssignedFacultyId, model.PrerequisiteCourseId);
        return View(model);
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var course = await _courseService.GetCourseByIdAsync(id);
        if (course == null) return NotFound();

        var model = new UpdateCourseDto
        {
            Id = course.Id,
            Title = course.Title,
            Description = course.Description,
            Credits = course.Credits,
            DepartmentId = course.DepartmentId,
            AssignedFacultyId = course.AssignedFacultyId,
            PrerequisiteCourseId = course.PrerequisiteCourseId
        };

        await LoadDropdownsAsync(model.DepartmentId, model.AssignedFacultyId, model.PrerequisiteCourseId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, UpdateCourseDto model)
    {
        if (id != model.Id) return NotFound();

        if (ModelState.IsValid)
        {
            var updated = await _courseService.UpdateCourseAsync(model);
            if (updated)
            {
                TempData["SuccessMessage"] = "Đã cập nhật môn học thành công!";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, "Không thể cập nhật môn học. Vui lòng thử lại.");
        }

        await LoadDropdownsAsync(model.DepartmentId, model.AssignedFacultyId, model.PrerequisiteCourseId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        // Môn đã có sinh viên đăng ký thì không được xóa
        if (await _courseService.HasEnrollmentsAsync(id))
        {
            TempData["ErrorMessage"] = "Không thể xóa môn học đã có sinh viên đăng ký.";
            return RedirectToAction(nameof(Index));
        }

        var deleted = await _courseService.DeleteCourseAsync(id);
        if (deleted)
            TempData["SuccessMessage"] = "Đã xóa môn học thành công!";
        else
            TempData["ErrorMessage"] = "Không thể xóa môn học này.";

        return RedirectToAction(nameof(Index));
    }

    // ===== Hàm hỗ trợ =====
    private async Task LoadDropdownsAsync(Guid? departmentId = null, Guid? facultyId = null, Guid? prerequisiteId = null)
    {
        ViewBag.Departments = new SelectList(await _courseService.GetDepartmentsAsync(), "Id", "Name", departmentId);
        ViewBag.Faculties = await BuildFacultySelectListAsync(facultyId);
        ViewBag.Prerequisites = new SelectList(await _courseService.GetAllCoursesAsync(), "Id", "Title", prerequisiteId);
    }

    // Danh sách giảng viên hiển thị họ tên (kèm mã khoa), thay vì mã giảng viên
    private async Task<SelectList> BuildFacultySelectListAsync(Guid? selectedId)
    {
        var faculties = await _courseService.GetFacultiesAsync();

        var items = faculties
            .Select(f => new { f.Id, Name = BuildFacultyLabel(f) })
            .OrderBy(x => x.Name)
            .ToList();

        return new SelectList(items, "Id", "Name", selectedId);
    }

    private static string BuildFacultyLabel(Faculty faculty)
    {
        var fullName = faculty.User == null
            ? faculty.FacultyId
            : $"{faculty.User.FirstName} {faculty.User.LastName}".Trim();

        var departmentCode = faculty.Department?.Code;
        return string.IsNullOrEmpty(departmentCode) ? fullName : $"{fullName} ({departmentCode})";
    }
}