using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Web.Models;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Administrator")]
public class DepartmentsController : Controller
{
    private readonly IDepartmentService _departmentService;

    public DepartmentsController(IDepartmentService departmentService)
    {
        _departmentService = departmentService;
    }

    public async Task<IActionResult> Index([FromQuery] DepartmentFilter filter)
    {
        filter.Page = Math.Max(filter.Page, 1);

        var result = await _departmentService.GetDepartmentsAsync(filter);

        if (result.TotalPages > 0 && filter.Page > result.TotalPages)
        {
            filter.Page = result.TotalPages;
            result = await _departmentService.GetDepartmentsAsync(filter);
        }

        return View(new ListViewModel<DepartmentFilter, DepartmentDto>
        {
            Filter = filter,
            Result = result
        });
    }

    public async Task<IActionResult> Details(Guid id)
    {
        var model = await _departmentService.GetDepartmentDetailAsync(id);
        if (model == null) return NotFound();
        return View(model);
    }

    public IActionResult Create()
    {
        return View(new CreateDepartmentDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateDepartmentDto model)
    {
        if (!ModelState.IsValid) return View(model);

        var (success, error) = await _departmentService.CreateAsync(model);
        if (success)
        {
            TempData["SuccessMessage"] = "Department added successfully!";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(nameof(model.Code), error ?? "Unable to save department.");
        return View(model);
    }

    public async Task<IActionResult> Edit(Guid id)
    {
        var model = await _departmentService.GetForEditAsync(id);
        if (model == null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, UpdateDepartmentDto model)
    {
        if (id != model.Id) return NotFound();
        if (!ModelState.IsValid) return View(model);

        var (success, error) = await _departmentService.UpdateAsync(model);
        if (success)
        {
            TempData["SuccessMessage"] = "Department updated successfully!";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError(nameof(model.Code), error ?? "Unable to update department.");
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var (success, error) = await _departmentService.DeleteAsync(id);

        if (success)
            TempData["SuccessMessage"] = "Department deleted successfully!";
        else
            TempData["ErrorMessage"] = error ?? "Unable to delete this department.";

        return RedirectToAction(nameof(Index));
    }
}