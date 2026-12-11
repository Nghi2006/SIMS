using Microsoft.AspNetCore.Identity;
using SIMS.Application.Interfaces;
using SIMS.Application.Services;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;
using SIMS.Persistence.CsvStorage;

var builder = WebApplication.CreateBuilder(args);

// Configure CSV storage directory (SIMS.Web/App_Data)
builder.Services.Configure<CsvStorageOptions>(options =>
{
    options.DataDirectory = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
});

// Add DI for CSV Repositories and Unit of Work
builder.Services.AddScoped<CsvUnitOfWork>();
builder.Services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<CsvUnitOfWork>());
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(CsvGenericRepository<>));

// Add Identity with CSV Stores
builder.Services.AddIdentity<AppUser, IdentityRole>()
    .AddUserStore<CsvUserStore>()
    .AddRoleStore<CsvRoleStore>()
    .AddDefaultUI()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
});

// Add DI for Services
builder.Services.AddScoped<IStudentService, StudentService>();
builder.Services.AddScoped<IFacultyService, FacultyService>();
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<IStudentPortalService, StudentPortalService>();
builder.Services.AddScoped<IDepartmentService, DepartmentService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<ILecturerService, LecturerService>();

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

var app = builder.Build();

// Seed CSV data
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        await CsvInitializer.SeedUsersAndRolesAsync(services);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred seeding the CSV files.");
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.UseStaticFiles();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

app.Run();

public partial class Program { }