using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using System.Security.Claims;

namespace SIMS.Web.Controllers;

[Authorize(Roles = "Student")]
public class StudentPortalController : Controller
{
    private const long AvatarMaxBytes = 2 * 1024 * 1024;   // 2 MB
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private const string AvatarUrlPrefix = "/uploads/avatars/";

    private readonly IStudentPortalService _studentPortalService;
    private readonly IWebHostEnvironment _environment;

    public StudentPortalController(IStudentPortalService studentPortalService, IWebHostEnvironment environment)
    {
        _studentPortalService = studentPortalService;
        _environment = environment;
    }

    private string GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    private string AvatarFolder => Path.Combine(_environment.WebRootPath, "uploads", "avatars");

    // ===== Personal Profile =====
    public async Task<IActionResult> Profile()
    {
        var profile = await _studentPortalService.GetProfileAsync(GetUserId());
        if (profile == null) return NotFound("Student profile not found.");
        return View(profile);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(AvatarMaxBytes + 512 * 1024)]
    public async Task<IActionResult> UploadAvatar(IFormFile? avatar)
    {
        if (avatar == null || avatar.Length == 0)
        {
            TempData["ErrorMessage"] = "Please select an image.";
            return RedirectToAction(nameof(Profile));
        }

        if (avatar.Length > AvatarMaxBytes)
        {
            TempData["ErrorMessage"] = "Image size must not exceed 2 MB.";
            return RedirectToAction(nameof(Profile));
        }

        var extension = Path.GetExtension(avatar.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            TempData["ErrorMessage"] = "Only JPG, PNG, or WEBP images are accepted.";
            return RedirectToAction(nameof(Profile));
        }

        // Verify actual file content signature, not just the file extension
        if (!await HasValidSignatureAsync(avatar, extension))
        {
            TempData["ErrorMessage"] = "The uploaded file is not a valid image.";
            return RedirectToAction(nameof(Profile));
        }

        // System-generated file name; never trust the client-supplied file name
        Directory.CreateDirectory(AvatarFolder);
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var physicalPath = Path.Combine(AvatarFolder, fileName);

        await using (var fileStream = new FileStream(physicalPath, FileMode.Create))
        {
            await avatar.CopyToAsync(fileStream);
        }

        var (success, previousPath) = await _studentPortalService.UpdateAvatarAsync(GetUserId(), AvatarUrlPrefix + fileName);
        if (!success)
        {
            DeleteAvatarFile(AvatarUrlPrefix + fileName);
            TempData["ErrorMessage"] = "Unable to update avatar. Please try again.";
            return RedirectToAction(nameof(Profile));
        }

        DeleteAvatarFile(previousPath);
        TempData["SuccessMessage"] = "Avatar updated successfully!";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveAvatar()
    {
        var (success, previousPath) = await _studentPortalService.UpdateAvatarAsync(GetUserId(), null);
        if (success)
        {
            DeleteAvatarFile(previousPath);
            TempData["SuccessMessage"] = "Avatar removed.";
        }
        else
        {
            TempData["ErrorMessage"] = "Unable to remove avatar.";
        }

        return RedirectToAction(nameof(Profile));
    }

    // ===== Course Registration =====
    public async Task<IActionResult> Registration([FromQuery] RegistrationFilter filter)
    {
        filter.Page = Math.Max(filter.Page, 1);

        var model = await _studentPortalService.GetRegistrationAsync(GetUserId(), filter);
        if (model == null) return NotFound("Student profile not found.");

        // If page exceeds the last page, fall back to the last page
        if (model.Courses.TotalPages > 0 && filter.Page > model.Courses.TotalPages)
        {
            filter.Page = model.Courses.TotalPages;
            model = await _studentPortalService.GetRegistrationAsync(GetUserId(), filter);
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Enroll(Guid courseId, string? search, string? status, int page = 1)
    {
        var (success, error) = await _studentPortalService.EnrollAsync(GetUserId(), courseId);

        if (success)
            TempData["SuccessMessage"] = "Course registered successfully!";
        else
            TempData["ErrorMessage"] = error ?? "Course registration failed.";

        return RedirectToAction(nameof(Registration), new { search, status, page });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Drop(Guid courseId, string? search, string? status, int page = 1)
    {
        var (success, error) = await _studentPortalService.DropAsync(GetUserId(), courseId);

        if (success)
            TempData["SuccessMessage"] = "Course dropped successfully!";
        else
            TempData["ErrorMessage"] = error ?? "Failed to drop course.";

        return RedirectToAction(nameof(Registration), new { search, status, page });
    }

    // ===== Transcript =====
    public async Task<IActionResult> MyGrades(Guid? semesterId)
    {
        var model = await _studentPortalService.GetMyGradesAsync(GetUserId(), semesterId);
        if (model == null) return NotFound("Student profile not found.");

        ViewBag.Semesters = new SelectList(await _studentPortalService.GetSemestersAsync(), "Id", "Name", semesterId);
        return View(model);
    }

    // ===== Helper Methods =====
    private static async Task<bool> HasValidSignatureAsync(IFormFile file, string extension)
    {
        var header = new byte[12];
        int read;

        await using (var stream = file.OpenReadStream())
        {
            read = await stream.ReadAsync(header, 0, header.Length);
        }

        if (read < 4) return false;

        return extension switch
        {
            ".jpg" or ".jpeg" => header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
            ".webp" => read >= 12
                       && header[0] == (byte)'R' && header[1] == (byte)'I' && header[2] == (byte)'F' && header[3] == (byte)'F'
                       && header[8] == (byte)'W' && header[9] == (byte)'E' && header[10] == (byte)'B' && header[11] == (byte)'P',
            _ => false
        };
    }

    // Only delete files inside the avatar folder (path traversal protection)
    private void DeleteAvatarFile(string? urlPath)
    {
        if (string.IsNullOrEmpty(urlPath) || !urlPath.StartsWith(AvatarUrlPrefix, StringComparison.Ordinal)) return;

        var fileName = Path.GetFileName(urlPath);
        if (string.IsNullOrEmpty(fileName)) return;

        var physicalPath = Path.Combine(AvatarFolder, fileName);
        if (System.IO.File.Exists(physicalPath))
        {
            System.IO.File.Delete(physicalPath);
        }
    }
}