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
        // Redirect unauthenticated users to the login page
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

        // Account has no assigned role or no corresponding profile
        return View();
    }
}