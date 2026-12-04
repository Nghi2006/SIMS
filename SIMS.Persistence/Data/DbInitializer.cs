using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Data;

public static class DbInitializer
{
    public static async Task SeedUsersAndRolesAsync(IServiceProvider serviceProvider)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<AppUser>>();
        var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

        // Ensure database is created
        await context.Database.MigrateAsync();

        string[] roleNames = { "Administrator", "Faculty", "Student" };
        foreach (var roleName in roleNames)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        // 1. Create Admin
        var adminEmail = "admin@sims.com";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser == null)
        {
            adminUser = new AppUser { UserName = adminEmail, Email = adminEmail, EmailConfirmed = true, FirstName = "System", LastName = "Admin" };
            await userManager.CreateAsync(adminUser, "Admin@123");
            await userManager.AddToRoleAsync(adminUser, "Administrator");
        }

        // 2. Create Departments
        var depts = new List<Department>
        {
            new Department { Code = "SE", Name = "Software Engineering", Description = "Khoa Kỹ thuật Phần mềm" },
            new Department { Code = "BA", Name = "Business Administration", Description = "Khoa Quản trị Kinh doanh" },
            new Department { Code = "GD", Name = "Graphic Design", Description = "Khoa Thiết kế Đồ họa" }
        };

        foreach (var d in depts)
        {
            if (!await context.Departments.AnyAsync(x => x.Code == d.Code))
            {
                context.Departments.Add(d);
            }
        }
        await context.SaveChangesAsync();

        var seDept = await context.Departments.FirstAsync(d => d.Code == "SE");
        var baDept = await context.Departments.FirstAsync(d => d.Code == "BA");
        var gdDept = await context.Departments.FirstAsync(d => d.Code == "GD");

        // 3. Create Faculties (3 faculties)
        var facultiesData = new[]
        {
            new { Email = "faculty@sims.com", First = "John", Last = "Doe", FId = "F123", Dept = seDept.Id },
            new { Email = "faculty2@sims.com", First = "Alice", Last = "Wong", FId = "F124", Dept = baDept.Id },
            new { Email = "faculty3@sims.com", First = "Bob", Last = "Smith", FId = "F125", Dept = gdDept.Id }
        };

        foreach (var f in facultiesData)
        {
            var user = await userManager.FindByEmailAsync(f.Email);
            if (user == null)
            {
                user = new AppUser { UserName = f.Email, Email = f.Email, EmailConfirmed = true, FirstName = f.First, LastName = f.Last };
                await userManager.CreateAsync(user, "Faculty@123");
                await userManager.AddToRoleAsync(user, "Faculty");
            }
            if (!await context.Faculties.AnyAsync(x => x.UserId == user.Id))
            {
                context.Faculties.Add(new Faculty { UserId = user.Id, FacultyId = f.FId, Title = "Dr", HireDate = DateTime.UtcNow.AddYears(-5), DepartmentId = f.Dept });
            }
        }
        await context.SaveChangesAsync();

        // 4. Create Students (10 students)
        var studentsData = new[]
        {
            new { Email = "student@sims.com", First = "Jane", Last = "Smith", SId = "SE12345", Dept = seDept.Id },
            new { Email = "se11111@sims.com", First = "Nguyen", Last = "Van A", SId = "SE11111", Dept = seDept.Id },
            new { Email = "se22222@sims.com", First = "Tran", Last = "Thi B", SId = "SE22222", Dept = seDept.Id },
            new { Email = "se33333@sims.com", First = "Le", Last = "Hoang C", SId = "SE33333", Dept = seDept.Id },
            new { Email = "se44444@sims.com", First = "Pham", Last = "Minh D", SId = "SE44444", Dept = seDept.Id },
            new { Email = "ba55555@sims.com", First = "Vo", Last = "Thi E", SId = "BA55555", Dept = baDept.Id },
            new { Email = "ba66666@sims.com", First = "Dang", Last = "Khoa", SId = "BA66666", Dept = baDept.Id },
            new { Email = "ba77777@sims.com", First = "Bui", Last = "Ngoc", SId = "BA77777", Dept = baDept.Id },
            new { Email = "gd88888@sims.com", First = "Ho", Last = "Tuan", SId = "GD88888", Dept = gdDept.Id },
            new { Email = "gd99999@sims.com", First = "Do", Last = "Quyen", SId = "GD99999", Dept = gdDept.Id }
        };

        foreach (var s in studentsData)
        {
            var user = await userManager.FindByEmailAsync(s.Email);
            if (user == null)
            {
                user = new AppUser { UserName = s.Email, Email = s.Email, EmailConfirmed = true, FirstName = s.First, LastName = s.Last };
                await userManager.CreateAsync(user, "Student@123"); // Note: Using standard password for demo
                await userManager.AddToRoleAsync(user, "Student");
            }
            if (!await context.Students.AnyAsync(x => x.UserId == user.Id))
            {
                context.Students.Add(new Student { UserId = user.Id, StudentId = s.SId, DateOfBirth = new DateTime(2002, 1, 1), Address = "Vietnam", EnrollmentDate = DateTime.UtcNow.AddYears(-1), DepartmentId = s.Dept });
            }
        }
        await context.SaveChangesAsync();

        // 5. Create Courses (5 courses)
        var f1 = await context.Faculties.FirstOrDefaultAsync(f => f.FacultyId == "F123");
        var f2 = await context.Faculties.FirstOrDefaultAsync(f => f.FacultyId == "F124");
        var f3 = await context.Faculties.FirstOrDefaultAsync(f => f.FacultyId == "F125");

        var coursesData = new[]
        {
            new { Code = "PRN211", Title = "Basic Cross-Platform App with .NET", Credits = 3, Dept = seDept.Id, Fac = f1?.Id },
            new { Code = "PRJ301", Title = "Java Web Application", Credits = 3, Dept = seDept.Id, Fac = f1?.Id },
            new { Code = "MGT101", Title = "Introduction to Management", Credits = 3, Dept = baDept.Id, Fac = f2?.Id },
            new { Code = "MKT201", Title = "Marketing Principles", Credits = 3, Dept = baDept.Id, Fac = f2?.Id },
            new { Code = "DSG101", Title = "Color Theory", Credits = 3, Dept = gdDept.Id, Fac = f3?.Id }
        };

        foreach (var c in coursesData)
        {
            if (!await context.Courses.AnyAsync(x => x.Code == c.Code))
            {
                context.Courses.Add(new Course { Code = c.Code, Title = c.Title, Description = "Sample description", Credits = c.Credits, DepartmentId = c.Dept, AssignedFacultyId = c.Fac });
            }
        }
        await context.SaveChangesAsync();

        // 6. Create Semesters
        if (!await context.Semesters.AnyAsync(s => s.Name == "Fall 2026"))
        {
            context.Semesters.Add(new Semester { Name = "Fall 2026", StartDate = new DateTime(2026, 9, 1), EndDate = new DateTime(2026, 12, 31), IsActive = true });
        }
        if (!await context.Semesters.AnyAsync(s => s.Name == "Spring 2026"))
        {
            context.Semesters.Add(new Semester { Name = "Spring 2026", StartDate = new DateTime(2026, 1, 1), EndDate = new DateTime(2026, 5, 31), IsActive = false });
        }
        await context.SaveChangesAsync();

        // 7. Enroll Students in Courses
        var semesterFall = await context.Semesters.FirstAsync(s => s.Name == "Fall 2026");
        var semesterSpring = await context.Semesters.FirstAsync(s => s.Name == "Spring 2026");
        var allStudents = await context.Students.ToListAsync();
        var prn211 = await context.Courses.FirstAsync(c => c.Code == "PRN211");
        var prj301 = await context.Courses.FirstAsync(c => c.Code == "PRJ301");

        // Enroll SE students in PRN211 and PRJ301
        var seStudents = allStudents.Where(s => s.DepartmentId == seDept.Id).ToList();
        foreach (var s in seStudents)
        {
            if (!await context.Enrollments.AnyAsync(e => e.StudentId == s.Id && e.CourseId == prn211.Id))
                context.Enrollments.Add(new Enrollment { StudentId = s.Id, CourseId = prn211.Id, SemesterId = semesterFall.Id, EnrollmentDate = DateTime.UtcNow });

            // Give them some grades in Spring
            if (!await context.Enrollments.AnyAsync(e => e.StudentId == s.Id && e.CourseId == prj301.Id))
                context.Enrollments.Add(new Enrollment { StudentId = s.Id, CourseId = prj301.Id, SemesterId = semesterSpring.Id, EnrollmentDate = DateTime.UtcNow.AddMonths(-6), Grade = new Random().Next(50, 100) / 10.0 });
        }
        await context.SaveChangesAsync();

        // 8. Dữ liệu mẫu bổ sung (giảng viên, sinh viên, môn học, đăng ký môn)
        await SeedExtraDataAsync(serviceProvider);
    }

    // ===== DỮ LIỆU MẪU BỔ SUNG (chạy lại nhiều lần vẫn an toàn) =====
    private static async Task<AppUser> EnsureUserAsync(
        UserManager<AppUser> userManager, string email, string first, string last, string password, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new AppUser { UserName = email, Email = email, EmailConfirmed = true, FirstName = first, LastName = last };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
                throw new InvalidOperationException($"Cannot create {email}: {string.Join("; ", result.Errors.Select(e => e.Description))}");
            await userManager.AddToRoleAsync(user, role);
        }
        return user;
    }

    public static async Task SeedExtraDataAsync(IServiceProvider serviceProvider)
    {
        var userManager = serviceProvider.GetRequiredService<UserManager<AppUser>>();
        var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

        var seDept = await context.Departments.FirstAsync(d => d.Code == "SE");
        var baDept = await context.Departments.FirstAsync(d => d.Code == "BA");
        var gdDept = await context.Departments.FirstAsync(d => d.Code == "GD");

        // 1. Thêm giảng viên (mỗi khoa có 2 giảng viên)
        var extraFaculties = new (string Email, string First, string Last, string Code, Guid DeptId)[]
        {
            ("faculty4@sims.com", "Linh", "Nguyen", "F126", seDept.Id),
            ("faculty5@sims.com", "David", "Tran", "F127", baDept.Id),
            ("faculty6@sims.com", "Emma", "Le", "F128", gdDept.Id)
        };

        foreach (var f in extraFaculties)
        {
            var user = await EnsureUserAsync(userManager, f.Email, f.First, f.Last, "Faculty@123", "Faculty");
            if (!await context.Faculties.AnyAsync(x => x.UserId == user.Id))
            {
                context.Faculties.Add(new Faculty
                {
                    UserId = user.Id,
                    FacultyId = f.Code,
                    Title = "MSc",
                    HireDate = DateTime.UtcNow.AddYears(-3),
                    DepartmentId = f.DeptId
                });
            }
        }
        await context.SaveChangesAsync();

        // 2. Thêm sinh viên
        var extraStudents = new (string Email, string First, string Last, string Code, Guid DeptId)[]
        {
            ("se55555@sims.com", "Huynh", "Gia Bao", "SE55555", seDept.Id),
            ("se66666@sims.com", "Truong", "My Linh", "SE66666", seDept.Id),
            ("se77777@sims.com", "Ly", "Hai Dang", "SE77777", seDept.Id),
            ("ba10101@sims.com", "Phan", "Thu Ha", "BA10101", baDept.Id),
            ("ba20202@sims.com", "Mai", "Quoc Viet", "BA20202", baDept.Id),
            ("ba30303@sims.com", "Cao", "Bao Tram", "BA30303", baDept.Id),
            ("gd40404@sims.com", "Dinh", "Anh Khoa", "GD40404", gdDept.Id),
            ("gd50505@sims.com", "Luong", "Thao Vy", "GD50505", gdDept.Id)
        };

        var index = 0;
        foreach (var s in extraStudents)
        {
            var user = await EnsureUserAsync(userManager, s.Email, s.First, s.Last, "Student@123", "Student");
            if (!await context.Students.AnyAsync(x => x.UserId == user.Id))
            {
                context.Students.Add(new Student
                {
                    UserId = user.Id,
                    StudentId = s.Code,
                    DateOfBirth = new DateTime(2002 + index % 3, 1 + index % 12, 5 + index % 20),
                    Address = "Can Tho City",
                    EnrollmentDate = DateTime.UtcNow.AddYears(-1),
                    DepartmentId = s.DeptId
                });
            }
            index++;
        }
        await context.SaveChangesAsync();

        // 3. Thêm môn học (mỗi môn thuộc một khoa và có giảng viên phụ trách cùng khoa)
        var facultyIdByCode = await context.Faculties.ToDictionaryAsync(f => f.FacultyId, f => f.Id);

        var extraCourses = new (string Code, string Title, int Credits, Guid DeptId, string FacultyCode)[]
        {
            ("DBI202", "Database Systems", 3, seDept.Id, "F126"),
            ("SWT301", "Software Testing", 3, seDept.Id, "F126"),
            ("ACC101", "Principles of Accounting", 3, baDept.Id, "F127"),
            ("FIN201", "Corporate Finance", 3, baDept.Id, "F127"),
            ("DSG201", "Digital Illustration", 3, gdDept.Id, "F128"),
            ("DSG301", "Motion Graphics", 3, gdDept.Id, "F128")
        };

        foreach (var c in extraCourses)
        {
            if (!await context.Courses.AnyAsync(x => x.Code == c.Code))
            {
                context.Courses.Add(new Course
                {
                    Code = c.Code,
                    Title = c.Title,
                    Description = "Sample description",
                    Credits = c.Credits,
                    DepartmentId = c.DeptId,
                    AssignedFacultyId = facultyIdByCode[c.FacultyCode]
                });
            }
        }
        await context.SaveChangesAsync();

        // 4. Đăng ký môn: mỗi sinh viên chỉ đăng ký môn thuộc khoa của mình
        var fall = await context.Semesters.FirstAsync(s => s.Name == "Fall 2026");
        var spring = await context.Semesters.FirstAsync(s => s.Name == "Spring 2026");
        var courses = await context.Courses.ToDictionaryAsync(c => c.Code, c => c);
        var students = await context.Students.ToListAsync();
        var deptCodeById = await context.Departments.ToDictionaryAsync(d => d.Id, d => d.Code);
        var rng = new Random(2026);

        // (mã môn, học kỳ, có điểm hay chưa)
        var plan = new Dictionary<string, (string Course, Semester Sem, bool Graded)[]>
        {
            ["SE"] = new[] { ("PRJ301", spring, true), ("PRN211", fall, false), ("DBI202", fall, false), ("SWT301", fall, false) },
            ["BA"] = new[] { ("MGT101", spring, true), ("MKT201", fall, false), ("ACC101", fall, false), ("FIN201", fall, false) },
            ["GD"] = new[] { ("DSG101", spring, true), ("DSG201", fall, false), ("DSG301", fall, false) }
        };

        foreach (var s in students)
        {
            if (!deptCodeById.TryGetValue(s.DepartmentId, out var deptCode) || !plan.ContainsKey(deptCode)) continue;

            foreach (var item in plan[deptCode])
            {
                var course = courses[item.Course];
                if (course.DepartmentId != s.DepartmentId) continue; // an toàn: đúng khoa
                if (await context.Enrollments.AnyAsync(e => e.StudentId == s.Id && e.CourseId == course.Id)) continue;

                context.Enrollments.Add(new Enrollment
                {
                    StudentId = s.Id,
                    CourseId = course.Id,
                    SemesterId = item.Sem.Id,
                    EnrollmentDate = item.Graded ? DateTime.UtcNow.AddMonths(-6) : DateTime.UtcNow,
                    Grade = item.Graded ? Math.Round(5 + rng.NextDouble() * 5, 1) : null
                });
            }
        }
        await context.SaveChangesAsync();
    }
}