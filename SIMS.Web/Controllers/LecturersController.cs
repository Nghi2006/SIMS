using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Web.Models;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class LecturersController : Controller
{
    private readonly ILecturerService _lecturerService;

    public LecturersController(ILecturerService lecturerService)
    {
        _lecturerService = lecturerService;
    }

    public async Task<IActionResult> Index([FromQuery] LecturerFilter filter)
    {
        filter.Page = Math.Max(filter.Page, 1);

        var result = await _lecturerService.GetLecturersAsync(filter);

        // If page exceeds the last page (e.g., after filtering), fall back to the last page
        if (result.TotalPages > 0 && filter.Page > result.TotalPages)
        {
            filter.Page = result.TotalPages;
            result = await _lecturerService.GetLecturersAsync(filter);
        }

        await LoadDepartmentsAsync(filter.DepartmentId);

        return View(new ListViewModel<LecturerFilter, LecturerDto>
        {
            Filter = filter,
            Result = result
        });
    }

    public async Task<IActionResult> Details(Guid id)
    {
        var model = await _lecturerService.GetLecturerDetailAsync(id);
        if (model == null) return NotFound();
        return View(model);
    }

    public async Task<IActionResult> Create()
    {
        await LoadDepartmentsAsync();
        return View(new CreateLecturerDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateLecturerDto model)
    {
        if (ModelState.IsValid)
        {
            var (success, error) = await _lecturerService.CreateAsync(model);
            if (success)
            {
                TempData["SuccessMessage"] = "Lecturer added successfully!";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, error ?? "Unable to add lecturer.");
        }

        await LoadDepartmentsAsync(model.DepartmentId);
        return View(model);
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var model = await _lecturerService.GetForEditAsync(id);
        if (model == null) return NotFound();

        await LoadDepartmentsAsync(model.DepartmentId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, UpdateLecturerDto model)
    {
        if (id != model.Id) return NotFound();

        if (ModelState.IsValid)
        {
            var (success, error) = await _lecturerService.UpdateAsync(model);
            if (success)
            {
                TempData["SuccessMessage"] = "Lecturer updated successfully!";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, error ?? "Unable to update lecturer.");
        }

        await LoadDepartmentsAsync(model.DepartmentId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var (success, error) = await _lecturerService.DeleteAsync(id);

        if (success)
            TempData["SuccessMessage"] = "Lecturer deleted successfully!";
        else
            TempData["ErrorMessage"] = error ?? "Unable to delete this lecturer.";

        return RedirectToAction(nameof(Index));
    }

    private async Task LoadDepartmentsAsync(Guid? selectedId = null)
    {
        ViewBag.Departments = new SelectList(await _lecturerService.GetDepartmentsAsync(), "Id", "Name", selectedId);
    }
}