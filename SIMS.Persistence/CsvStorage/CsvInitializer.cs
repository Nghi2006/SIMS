using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Persistence.CsvStorage;

public static class CsvInitializer
{
    public static async Task SeedUsersAndRolesAsync(IServiceProvider serviceProvider)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<AppUser>>();
        var unitOfWork = serviceProvider.GetRequiredService<IUnitOfWork>();

        // 1. Seed Default Roles
        string[] roleNames = { "Administrator", "Faculty", "Student" };
        foreach (var roleName in roleNames)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        // 2. Seed Admin Account
        var adminEmail = "admin@sims.com";
        if (await userManager.FindByEmailAsync(adminEmail) == null)
        {
            var adminUser = new AppUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                FirstName = "System",
                LastName = "Admin"
            };
            await userManager.CreateAsync(adminUser, "Admin@123");
            await userManager.AddToRoleAsync(adminUser, "Administrator");
        }

        // 3. Seed Departments
        var deptRepo = unitOfWork.Repository<Department>();
        var existingDepts = (await deptRepo.GetAllAsync()).ToList();

        var defaultDepts = new[]
        {
            new Department { Code = "SE", Name = "Software Engineering", Description = "Department of Software Engineering" },
            new Department { Code = "BA", Name = "Business Administration", Description = "Department of Business Administration" },
            new Department { Code = "GD", Name = "Graphic Design", Description = "Department of Graphic Design" }
        };

        foreach (var d in defaultDepts)
        {
            if (!existingDepts.Any(x => x.Code == d.Code))
            {
                await deptRepo.AddAsync(d);
                existingDepts.Add(d);
            }
        }
        await unitOfWork.CompleteAsync();

        var seDept = existingDepts.First(d => d.Code == "SE");
        var baDept = existingDepts.First(d => d.Code == "BA");
        var gdDept = existingDepts.First(d => d.Code == "GD");

        // 4. Seed Faculty Members
        var facultyRepo = unitOfWork.Repository<Faculty>();
        var existingFaculties = (await facultyRepo.GetAllAsync()).ToList();

        var facultiesData = new[]
        {
            new { Email = "faculty@sims.com", First = "John", Last = "Doe", FId = "F123", Title = "Dr", Dept = seDept.Id },
            new { Email = "faculty2@sims.com", First = "Alice", Last = "Wong", FId = "F124", Title = "Dr", Dept = baDept.Id },
            new { Email = "faculty3@sims.com", First = "Bob", Last = "Smith", FId = "F125", Title = "Dr", Dept = gdDept.Id },
            new { Email = "faculty4@sims.com", First = "Linh", Last = "Nguyen", FId = "F126", Title = "MSc", Dept = seDept.Id },
            new { Email = "faculty5@sims.com", First = "David", Last = "Tran", FId = "F127", Title = "MSc", Dept = baDept.Id },
            new { Email = "faculty6@sims.com", First = "Emma", Last = "Le", FId = "F128", Title = "MSc", Dept = gdDept.Id }
        };

        foreach (var f in facultiesData)
        {
            var user = await EnsureUserAsync(userManager, f.Email, f.First, f.Last, "Faculty@123", "Faculty");
            if (!existingFaculties.Any(x => x.UserId == user.Id))
            {
                var faculty = new Faculty
                {
                    UserId = user.Id,
                    FacultyId = f.FId,
                    Title = f.Title,
                    HireDate = DateTime.UtcNow.AddYears(-4),
                    DepartmentId = f.Dept
                };
                await facultyRepo.AddAsync(faculty);
                existingFaculties.Add(faculty);
            }
        }
        await unitOfWork.CompleteAsync();

        // 5. Seed Students
        var studentRepo = unitOfWork.Repository<Student>();
        var existingStudents = (await studentRepo.GetAllAsync()).ToList();

        var studentsData = new[]
        {
            new { Email = "student@sims.com", First = "Jane", Last = "Smith", SId = "SE12345", Dept = seDept.Id },
            new { Email = "se11111@sims.com", First = "Nguyen", Last = "Van A", SId = "SE11111", Dept = seDept.Id },
            new { Email = "se22222@sims.com", First = "Tran", Last = "Thi B", SId = "SE22222", Dept = seDept.Id },
            new { Email = "se33333@sims.com", First = "Le", Last = "Hoang C", SId = "SE33333", Dept = seDept.Id },
            new { Email = "se44444@sims.com", First = "Pham", Last = "Minh D", SId = "SE44444", Dept = seDept.Id },
            new { Email = "se55555@sims.com", First = "Huynh", Last = "Gia Bao", SId = "SE55555", Dept = seDept.Id },
            new { Email = "ba55555@sims.com", First = "Vo", Last = "Thi E", SId = "BA55555", Dept = baDept.Id },
            new { Email = "ba66666@sims.com", First = "Dang", Last = "Khoa", SId = "BA66666", Dept = baDept.Id },
            new { Email = "ba77777@sims.com", First = "Bui", Last = "Ngoc", SId = "BA77777", Dept = baDept.Id },
            new { Email = "gd88888@sims.com", First = "Ho", Last = "Tuan", SId = "GD88888", Dept = gdDept.Id },
            new { Email = "gd99999@sims.com", First = "Do", Last = "Quyen", SId = "GD99999", Dept = gdDept.Id }
        };

        int idx = 0;
        foreach (var s in studentsData)
        {
            var user = await EnsureUserAsync(userManager, s.Email, s.First, s.Last, "Student@123", "Student");
            if (!existingStudents.Any(x => x.UserId == user.Id))
            {
                var student = new Student
                {
                    UserId = user.Id,
                    StudentId = s.SId,
                    DateOfBirth = new DateTime(2002 + idx % 3, 1 + idx % 12, 5 + idx % 20),
                    Address = "Can Tho City",
                    EnrollmentDate = DateTime.UtcNow.AddYears(-1),
                    DepartmentId = s.Dept
                };
                await studentRepo.AddAsync(student);
                existingStudents.Add(student);
            }
            idx++;
        }
        await unitOfWork.CompleteAsync();

        // 6. Seed Courses
        var courseRepo = unitOfWork.Repository<Course>();
        var existingCourses = (await courseRepo.GetAllAsync()).ToList();
        var facultyIdByCode = existingFaculties.ToDictionary(f => f.FacultyId, f => f.Id);

        var coursesData = new[]
        {
            new { Code = "PRN211", Title = "Basic Cross-Platform App with .NET", Credits = 3, Dept = seDept.Id, FacCode = "F123" },
            new { Code = "PRJ301", Title = "Java Web Application", Credits = 3, Dept = seDept.Id, FacCode = "F123" },
            new { Code = "DBI202", Title = "Database Systems", Credits = 3, Dept = seDept.Id, FacCode = "F126" },
            new { Code = "SWT301", Title = "Software Testing", Credits = 3, Dept = seDept.Id, FacCode = "F126" },
            new { Code = "MGT101", Title = "Introduction to Management", Credits = 3, Dept = baDept.Id, FacCode = "F124" },
            new { Code = "MKT201", Title = "Marketing Principles", Credits = 3, Dept = baDept.Id, FacCode = "F124" },
            new { Code = "ACC101", Title = "Principles of Accounting", Credits = 3, Dept = baDept.Id, FacCode = "F127" },
            new { Code = "DSG101", Title = "Color Theory", Credits = 3, Dept = gdDept.Id, FacCode = "F125" },
            new { Code = "DSG201", Title = "Digital Illustration", Credits = 3, Dept = gdDept.Id, FacCode = "F128" }
        };

        foreach (var c in coursesData)
        {
            if (!existingCourses.Any(x => x.Code == c.Code))
            {
                var course = new Course
                {
                    Code = c.Code,
                    Title = c.Title,
                    Description = "Sample description",
                    Credits = c.Credits,
                    DepartmentId = c.Dept,
                    AssignedFacultyId = facultyIdByCode.GetValueOrDefault(c.FacCode)
                };
                await courseRepo.AddAsync(course);
                existingCourses.Add(course);
            }
        }
        await unitOfWork.CompleteAsync();

        // 7. Seed Semesters
        var semesterRepo = unitOfWork.Repository<Semester>();
        var existingSemesters = (await semesterRepo.GetAllAsync()).ToList();

        if (!existingSemesters.Any(s => s.Name == "Fall 2026"))
        {
            var fall = new Semester { Name = "Fall 2026", StartDate = new DateTime(2026, 9, 1), EndDate = new DateTime(2026, 12, 31), IsActive = true };
            await semesterRepo.AddAsync(fall);
            existingSemesters.Add(fall);
        }
        if (!existingSemesters.Any(s => s.Name == "Spring 2026"))
        {
            var spring = new Semester { Name = "Spring 2026", StartDate = new DateTime(2026, 1, 1), EndDate = new DateTime(2026, 5, 31), IsActive = false };
            await semesterRepo.AddAsync(spring);
            existingSemesters.Add(spring);
        }
        await unitOfWork.CompleteAsync();

        // 8. Seed Sample Course Enrollments & Grades
        var enrollmentRepo = unitOfWork.Repository<Enrollment>();
        var existingEnrollments = (await enrollmentRepo.GetAllAsync()).ToList();

        var fallSem = existingSemesters.First(s => s.Name == "Fall 2026");
        var springSem = existingSemesters.First(s => s.Name == "Spring 2026");
        var courseByCode = existingCourses.ToDictionary(c => c.Code, c => c);
        var deptCodeById = existingDepts.ToDictionary(d => d.Id, d => d.Code);
        var rng = new Random(2026);

        var plan = new Dictionary<string, (string Course, Semester Sem, bool Graded)[]>
        {
            ["SE"] = new[] { ("PRJ301", springSem, true), ("PRN211", fallSem, false), ("DBI202", fallSem, false) },
            ["BA"] = new[] { ("MGT101", springSem, true), ("MKT201", fallSem, false), ("ACC101", fallSem, false) },
            ["GD"] = new[] { ("DSG101", springSem, true), ("DSG201", fallSem, false) }
        };

        foreach (var s in existingStudents)
        {
            if (!deptCodeById.TryGetValue(s.DepartmentId, out var deptCode) || !plan.ContainsKey(deptCode))
                continue;

            foreach (var item in plan[deptCode])
            {
                if (!courseByCode.TryGetValue(item.Course, out var course)) continue;
                if (existingEnrollments.Any(e => e.StudentId == s.Id && e.CourseId == course.Id)) continue;

                var enrollment = new Enrollment
                {
                    StudentId = s.Id,
                    CourseId = course.Id,
                    SemesterId = item.Sem.Id,
                    EnrollmentDate = item.Graded ? DateTime.UtcNow.AddMonths(-6) : DateTime.UtcNow,
                    Grade = item.Graded ? Math.Round(5 + rng.NextDouble() * 5, 1) : null
                };
                await enrollmentRepo.AddAsync(enrollment);
                existingEnrollments.Add(enrollment);
            }
        }
        await unitOfWork.CompleteAsync();

        // 9. Seed Bulk Students (10,000 total records for performance & pagination testing)
        if (existingStudents.Count < 10000)
        {
            var deptIds = existingDepts.Select(d => d.Id).ToList();
            if (deptIds.Count > 0)
            {
                var bulkRng = new Random(42);
                var toCreate = 10000 - existingStudents.Count;

                for (int i = 1; i <= toCreate; i++)
                {
                    await studentRepo.AddAsync(new Student
                    {
                        UserId = string.Empty,
                        StudentId = $"SE{(10000 + i):D5}",
                        DateOfBirth = new DateTime(2004, 1, 1).AddDays(bulkRng.Next(1000)),
                        Address = "Can Tho City",
                        EnrollmentDate = DateTime.UtcNow.AddYears(-1),
                        DepartmentId = deptIds[i % deptIds.Count],
                        IsDeleted = false
                    });
                }
                await unitOfWork.CompleteAsync();
            }
        }
    }

    private static async Task<AppUser> EnsureUserAsync(
        UserManager<AppUser> userManager, string email, string first, string last, string password, string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new AppUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = first,
                LastName = last
            };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
                throw new InvalidOperationException($"Cannot create {email}: {string.Join("; ", result.Errors.Select(e => e.Description))}");
            await userManager.AddToRoleAsync(user, role);
        }
        return user;
    }
}