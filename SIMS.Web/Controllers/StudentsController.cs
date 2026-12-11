using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Web.Models;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class StudentsController : Controller
{
    private readonly IStudentService _studentService;

    public StudentsController(IStudentService studentService)
    {
        _studentService = studentService;
    }

    // ===== Filtered and Paginated List =====
    public async Task<IActionResult> Index([FromQuery] StudentFilter filter)
    {
        filter.Page = Math.Max(filter.Page, 1);

        var result = await _studentService.GetStudentsAsync(filter);

        // If page exceeds the last page (e.g., after filtering), fall back to the last page
        if (result.TotalPages > 0 && filter.Page > result.TotalPages)
        {
            filter.Page = result.TotalPages;
            result = await _studentService.GetStudentsAsync(filter);
        }

        await LoadDepartmentsAsync(filter.DepartmentId);

        return View(new ListViewModel<StudentFilter, StudentDto>
        {
            Filter = filter,
            Result = result
        });
    }

    public async Task<IActionResult> Create()
    {
        await LoadDepartmentsAsync();
        return View(new CreateStudentDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateStudentDto model)
    {
        if (ModelState.IsValid)
        {
            var (success, error) = await _studentService.CreateAsync(model);
            if (success)
            {
                TempData["SuccessMessage"] = "Student added successfully!";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, error ?? "Unable to add student.");
        }

        await LoadDepartmentsAsync(model.DepartmentId);
        return View(model);
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var model = await _studentService.GetForEditAsync(id);
        if (model == null) return NotFound();

        await LoadDepartmentsAsync(model.DepartmentId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, UpdateStudentDto model)
    {
        if (id != model.Id) return NotFound();

        if (ModelState.IsValid)
        {
            var (success, error) = await _studentService.UpdateAsync(model);
            if (success)
            {
                TempData["SuccessMessage"] = "Student updated successfully!";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, error ?? "Unable to update student.");
        }

        await LoadDepartmentsAsync(model.DepartmentId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var (success, error) = await _studentService.DeleteAsync(id);

        if (success)
            TempData["SuccessMessage"] = "Student deleted successfully!";
        else
            TempData["ErrorMessage"] = error ?? "Unable to delete this student.";

        return RedirectToAction(nameof(Index));
    }

    private async Task LoadDepartmentsAsync(Guid? selectedId = null)
    {
        ViewBag.Departments = new SelectList(await _studentService.GetDepartmentsAsync(), "Id", "Name", selectedId);
    }
}