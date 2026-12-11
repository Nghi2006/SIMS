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
    private readonly IStudentService _studentService;

    public CoursesController(ICourseService courseService, IStudentService studentService)
    {
        _courseService = courseService;
        _studentService = studentService;
    }

    // ===== Filtered and Paginated List =====
    public async Task<IActionResult> Index([FromQuery] CourseFilter filter)
    {
        filter.Page = Math.Max(filter.Page, 1);

        var result = await _courseService.GetCoursesAsync(filter);

        // If page exceeds the last page (e.g., after filtering), fall back to the last page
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
                TempData["SuccessMessage"] = "Course created successfully!";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(nameof(model.Code), "Unable to save course. The course code may already exist.");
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
                TempData["SuccessMessage"] = "Course updated successfully!";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, "Unable to update course. Please try again.");
        }

        await LoadDropdownsAsync(model.DepartmentId, model.AssignedFacultyId, model.PrerequisiteCourseId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        // Courses with enrolled students cannot be deleted
        if (await _courseService.HasEnrollmentsAsync(id))
        {
            TempData["ErrorMessage"] = "Cannot delete a course that already has enrolled students.";
            return RedirectToAction(nameof(Index));
        }

        var deleted = await _courseService.DeleteCourseAsync(id);
        if (deleted)
            TempData["SuccessMessage"] = "Course deleted successfully!";
        else
            TempData["ErrorMessage"] = "Unable to delete this course.";

        return RedirectToAction(nameof(Index));
    }

    // ===== Assign Student to Course (Administrator) =====
    [HttpGet]
    public async Task<IActionResult> AssignStudent(Guid? courseId)
    {
        var courses = await _courseService.GetAllCoursesAsync();
        var studentPage = await _studentService.GetStudentsAsync(new StudentFilter { Page = 1, PageSize = 100 });

        ViewBag.Courses = new SelectList(courses.Select(c => new
        {
            Id = c.Id,
            Display = $"{c.Code} - {c.Title} ({c.DepartmentName})"
        }), "Id", "Display", courseId);

        ViewBag.Students = new SelectList(studentPage.Items.Select(s => new
        {
            Id = s.Id,
            Display = $"{s.StudentId} - {s.FullName} ({s.DepartmentName})"
        }), "Id", "Display");

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignStudent(Guid studentId, Guid courseId)
    {
        var result = await _courseService.AssignStudentToCourseAsync(studentId, courseId);
        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = "Student has been successfully assigned to the course!";
            return RedirectToAction(nameof(AssignStudent), new { courseId });
        }

        ModelState.AddModelError(string.Empty, result.ErrorMessage);
        return await AssignStudent(courseId);
    }

    // ===== Helper Methods =====
    private async Task LoadDropdownsAsync(Guid? departmentId = null, Guid? facultyId = null, Guid? prerequisiteId = null)
    {
        ViewBag.Departments = new SelectList(await _courseService.GetDepartmentsAsync(), "Id", "Name", departmentId);
        ViewBag.Faculties = await BuildFacultySelectListAsync(facultyId);
        ViewBag.Prerequisites = new SelectList(await _courseService.GetAllCoursesAsync(), "Id", "Title", prerequisiteId);
    }

    // Lecturer dropdown list displaying full name (with department code) instead of faculty code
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