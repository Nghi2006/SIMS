using Microsoft.AspNetCore.Mvc;
using SIMS.Application.Interfaces;
using System.Security.Claims;

namespace SIMS.Web.Controllers;

public class HomeController : Controller
{
    private readonly IDashboardService _dashboardService;

    public HomeController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    public async Task<IActionResult> Index()
    {
        // Chưa đăng nhập thì chuyển tới trang đăng nhập
        if (User.Identity?.IsAuthenticated != true)
        {
            return RedirectToPage("/Account/Login", new { area = "Identity" });
        }

        if (User.IsInRole("Administrator"))
        {
            return View("AdminDashboard", await _dashboardService.GetAdminDashboardAsync());
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (userId != null && User.IsInRole("Faculty"))
        {
            var model = await _dashboardService.GetFacultyDashboardAsync(userId);
            if (model != null) return View("FacultyDashboard", model);
        }

        if (userId != null && User.IsInRole("Student"))
        {
            var model = await _dashboardService.GetStudentDashboardAsync(userId);
            if (model != null) return View("StudentDashboard", model);
        }

        // Tài khoản chưa có vai trò hoặc chưa có hồ sơ tương ứng
        return View();
    }
}