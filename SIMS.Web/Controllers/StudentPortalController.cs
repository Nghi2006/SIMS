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

    // ===== Hồ sơ cá nhân =====
    public async Task<IActionResult> Profile()
    {
        var profile = await _studentPortalService.GetProfileAsync(GetUserId());
        if (profile == null) return NotFound("Không tìm thấy hồ sơ sinh viên.");
        return View(profile);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(AvatarMaxBytes + 512 * 1024)]
    public async Task<IActionResult> UploadAvatar(IFormFile? avatar)
    {
        if (avatar == null || avatar.Length == 0)
        {
            TempData["ErrorMessage"] = "Vui lòng chọn một ảnh.";
            return RedirectToAction(nameof(Profile));
        }

        if (avatar.Length > AvatarMaxBytes)
        {
            TempData["ErrorMessage"] = "Ảnh không được vượt quá 2 MB.";
            return RedirectToAction(nameof(Profile));
        }

        var extension = Path.GetExtension(avatar.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            TempData["ErrorMessage"] = "Chỉ chấp nhận ảnh định dạng JPG, PNG hoặc WEBP.";
            return RedirectToAction(nameof(Profile));
        }

        // Kiểm tra nội dung thật của tệp, không chỉ dựa vào đuôi tệp
        if (!await HasValidSignatureAsync(avatar, extension))
        {
            TempData["ErrorMessage"] = "Tệp tải lên không phải là ảnh hợp lệ.";
            return RedirectToAction(nameof(Profile));
        }

        // Tên tệp do hệ thống tự đặt, không dùng tên người dùng gửi lên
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
            TempData["ErrorMessage"] = "Không thể cập nhật ảnh đại diện. Vui lòng thử lại.";
            return RedirectToAction(nameof(Profile));
        }

        DeleteAvatarFile(previousPath);
        TempData["SuccessMessage"] = "Đã cập nhật ảnh đại diện!";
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
            TempData["SuccessMessage"] = "Đã xóa ảnh đại diện.";
        }
        else
        {
            TempData["ErrorMessage"] = "Không thể xóa ảnh đại diện.";
        }

        return RedirectToAction(nameof(Profile));
    }

    // ===== Đăng ký môn học =====
    public async Task<IActionResult> Registration([FromQuery] RegistrationFilter filter)
    {
        filter.Page = Math.Max(filter.Page, 1);

        var model = await _studentPortalService.GetRegistrationAsync(GetUserId(), filter);
        if (model == null) return NotFound("Không tìm thấy hồ sơ sinh viên.");

        // Nếu số trang vượt quá trang cuối thì lùi về trang cuối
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
            TempData["SuccessMessage"] = "Đăng ký học phần thành công!";
        else
            TempData["ErrorMessage"] = error ?? "Đăng ký thất bại.";

        return RedirectToAction(nameof(Registration), new { search, status, page });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Drop(Guid courseId, string? search, string? status, int page = 1)
    {
        var (success, error) = await _studentPortalService.DropAsync(GetUserId(), courseId);

        if (success)
            TempData["SuccessMessage"] = "Hủy đăng ký học phần thành công!";
        else
            TempData["ErrorMessage"] = error ?? "Hủy đăng ký thất bại.";

        return RedirectToAction(nameof(Registration), new { search, status, page });
    }

    // ===== Bảng điểm =====
    public async Task<IActionResult> MyGrades(Guid? semesterId)
    {
        var model = await _studentPortalService.GetMyGradesAsync(GetUserId(), semesterId);
        if (model == null) return NotFound("Không tìm thấy hồ sơ sinh viên.");

        ViewBag.Semesters = new SelectList(await _studentPortalService.GetSemestersAsync(), "Id", "Name", semesterId);
        return View(model);
    }

    // ===== Hàm hỗ trợ =====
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

    // Chỉ xóa tệp nằm trong thư mục ảnh đại diện (chống đường dẫn lạ)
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