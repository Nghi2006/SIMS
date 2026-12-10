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

        // Nếu số trang vượt quá trang cuối (ví dụ sau khi lọc) thì lùi về trang cuối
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
                TempData["SuccessMessage"] = "Đã thêm giảng viên thành công!";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, error ?? "Không thể thêm giảng viên.");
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
                TempData["SuccessMessage"] = "Đã cập nhật giảng viên thành công!";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, error ?? "Không thể cập nhật giảng viên.");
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
            TempData["SuccessMessage"] = "Đã xóa giảng viên thành công!";
        else
            TempData["ErrorMessage"] = error ?? "Không thể xóa giảng viên này.";

        return RedirectToAction(nameof(Index));
    }

    private async Task LoadDepartmentsAsync(Guid? selectedId = null)
    {
        ViewBag.Departments = new SelectList(await _lecturerService.GetDepartmentsAsync(), "Id", "Name", selectedId);
    }
}