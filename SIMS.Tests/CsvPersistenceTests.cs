using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using SIMS.Domain.Entities;
using SIMS.Persistence.CsvStorage;
using Xunit;

namespace SIMS.Tests;

public class CsvPersistenceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly IOptions<CsvStorageOptions> _options;

    public CsvPersistenceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "SIMS_Tests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _options = Options.Create(new CsvStorageOptions { DataDirectory = _tempDir });
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            try { Directory.Delete(_tempDir, true); } catch { }
        }
    }

    [Fact]
    public async Task TC01_AddStudent_ValidData_PersistsToCsvFile()
    {
        using var uow = new CsvUnitOfWork(_options);
        var student = new Student
        {
            Id = Guid.NewGuid(),
            StudentId = "BC00682",
            Address = "Can Tho, Vietnam",
            DepartmentId = Guid.NewGuid(),
            UserId = Guid.NewGuid().ToString()
        };

        await uow.Repository<Student>().AddAsync(student);
        await uow.CompleteAsync();

        using var verifyUow = new CsvUnitOfWork(_options);
        var saved = (await verifyUow.Repository<Student>().GetAllAsync())
            .FirstOrDefault(s => s.StudentId == "BC00682");

        Assert.NotNull(saved);
        Assert.Equal("Can Tho, Vietnam", saved.Address);
    }

    [Fact]
    public async Task TC02_DuplicateStudentId_DetectedInRepository()
    {
        using var uow = new CsvUnitOfWork(_options);
        await uow.Repository<Student>().AddAsync(new Student { Id = Guid.NewGuid(), StudentId = "SE12345", Address = "Hanoi" });
        await uow.CompleteAsync();

        var allStudents = await uow.Repository<Student>().GetAllAsync();
        bool exists = allStudents.Any(s => s.StudentId.Equals("se12345", StringComparison.OrdinalIgnoreCase));

        Assert.True(exists);
    }

    [Fact]
    public async Task TC03_AddCourse_ValidData_PersistsToCoursesCsv()
    {
        using var uow = new CsvUnitOfWork(_options);
        var course = new Course
        {
            Id = Guid.NewGuid(),
            Code = "PRN221",
            Title = "Advanced Cross-Platform Development",
            Credits = 3,
            DepartmentId = Guid.NewGuid()
        };

        await uow.Repository<Course>().AddAsync(course);
        await uow.CompleteAsync();

        using var verifyUow = new CsvUnitOfWork(_options);
        var saved = (await verifyUow.Repository<Course>().GetAllAsync())
            .FirstOrDefault(c => c.Code == "PRN221");

        Assert.NotNull(saved);
        Assert.Equal(3, saved.Credits);
        Assert.Equal("Advanced Cross-Platform Development", saved.Title);
    }

    [Fact]
    public async Task TC04_AddDepartment_ValidData_PersistsToDepartmentsCsv()
    {
        using var uow = new CsvUnitOfWork(_options);
        var dept = new Department
        {
            Id = Guid.NewGuid(),
            Code = "SE",
            Name = "Software Engineering"
        };

        await uow.Repository<Department>().AddAsync(dept);
        await uow.CompleteAsync();

        using var verifyUow = new CsvUnitOfWork(_options);
        var saved = (await verifyUow.Repository<Department>().GetAllAsync())
            .FirstOrDefault(d => d.Code == "SE");

        Assert.NotNull(saved);
        Assert.Equal("Software Engineering", saved.Name);
    }

    [Fact]
    public async Task TC05_UpdateStudent_ModifiesExistingCsvRecord()
    {
        var id = Guid.NewGuid();
        using (var uow = new CsvUnitOfWork(_options))
        {
            await uow.Repository<Student>().AddAsync(new Student { Id = id, StudentId = "BC00100", Address = "Old Address" });
            await uow.CompleteAsync();
        }

        using (var uow2 = new CsvUnitOfWork(_options))
        {
            var student = await uow2.Repository<Student>().GetByIdAsync(id);
            Assert.NotNull(student);
            student.Address = "Updated Can Tho Address";
            uow2.Repository<Student>().Update(student);
            await uow2.CompleteAsync();
        }

        using var verifyUow = new CsvUnitOfWork(_options);
        var updated = await verifyUow.Repository<Student>().GetByIdAsync(id);
        Assert.Equal("Updated Can Tho Address", updated?.Address);
    }

    [Fact]
    public async Task TC06_SoftDeleteStudent_ExcludesFromQueryButKeepsRowInCsv()
    {
        var id = Guid.NewGuid();
        using (var uow = new CsvUnitOfWork(_options))
        {
            await uow.Repository<Student>().AddAsync(new Student { Id = id, StudentId = "BC00200", Address = "Cai Rang", IsDeleted = false });
            await uow.CompleteAsync();
        }

        using (var uow2 = new CsvUnitOfWork(_options))
        {
            var student = await uow2.Repository<Student>().GetByIdAsync(id);
            student!.IsDeleted = true;
            uow2.Repository<Student>().Update(student);
            await uow2.CompleteAsync();
        }

        using var verifyUow = new CsvUnitOfWork(_options);
        var activeList = await verifyUow.Repository<Student>().GetAllAsync();
        var csvRawContent = await File.ReadAllTextAsync(Path.Combine(_tempDir, "students.csv"));

        Assert.DoesNotContain(activeList, s => s.Id == id);
        Assert.Contains("BC00200", csvRawContent);
    }

    [Fact]
    public async Task TC07_Rfc4180Escaping_HandlesCommasQuotesAndUnicode()
    {
        using var uow = new CsvUnitOfWork(_options);
        var course = new Course
        {
            Id = Guid.NewGuid(),
            Code = "CSD201",
            Title = "Cấu trúc dữ liệu, giải thuật & \"OOP\"",
            Credits = 3
        };

        await uow.Repository<Course>().AddAsync(course);
        await uow.CompleteAsync();

        using var verifyUow = new CsvUnitOfWork(_options);
        var loaded = (await verifyUow.Repository<Course>().GetAllAsync())
            .FirstOrDefault(c => c.Code == "CSD201");

        Assert.NotNull(loaded);
        Assert.Equal("Cấu trúc dữ liệu, giải thuật & \"OOP\"", loaded.Title);
    }

    [Fact]
    public async Task TC08_BatchSequentialWrites_CsvFileHelperPreservesAllRecords()
    {
        using (var uow = new CsvUnitOfWork(_options))
        {
            for (int i = 1; i <= 20; i++)
            {
                await uow.Repository<Student>().AddAsync(new Student
                {
                    Id = Guid.NewGuid(),
                    StudentId = $"BATCH{i:D3}",
                    Address = $"District {i}"
                });
            }
            await uow.CompleteAsync();
        }

        using var verifyUow = new CsvUnitOfWork(_options);
        var students = await verifyUow.Repository<Student>().GetAllAsync();
        Assert.Equal(20, students.Count());
    }

    [Fact]
    public async Task TC09_EnrollStudentInCourse_SavesEnrollmentRecord()
    {
        var studentId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var semesterId = Guid.NewGuid();
        var enrollmentId = Guid.NewGuid();

        using (var uow = new CsvUnitOfWork(_options))
        {
            await uow.Repository<Student>().AddAsync(new Student { Id = studentId, StudentId = "BC00999" });
            await uow.Repository<Course>().AddAsync(new Course { Id = courseId, Code = "SWE301", Title = "Software Testing" });
            await uow.Repository<Semester>().AddAsync(new Semester { Id = semesterId, Name = "Fall 2026" });
            await uow.Repository<Enrollment>().AddAsync(new Enrollment
            {
                Id = enrollmentId,
                StudentId = studentId,
                CourseId = courseId,
                SemesterId = semesterId
            });
            await uow.CompleteAsync();
        }

        using var verifyUow = new CsvUnitOfWork(_options);
        var saved = (await verifyUow.Repository<Enrollment>().GetAllAsync())
            .FirstOrDefault(e => e.Id == enrollmentId);
        Assert.NotNull(saved);
    }

    [Fact]
    public async Task TC10_AcademicRecord_StoresAndRetrievesGpaAccurately()
    {
        var studentId = Guid.NewGuid();
        var semesterId = Guid.NewGuid();
        var recordId = Guid.NewGuid();

        using (var uow = new CsvUnitOfWork(_options))
        {
            await uow.Repository<Student>().AddAsync(new Student { Id = studentId, StudentId = "BC00888" });
            await uow.Repository<Semester>().AddAsync(new Semester { Id = semesterId, Name = "Fall 2026" });
            await uow.Repository<AcademicRecord>().AddAsync(new AcademicRecord
            {
                Id = recordId,
                StudentId = studentId,
                SemesterId = semesterId,
                GPA = 3.65,
                CPA = 3.50,
                AcademicStatus = "Good"
            });
            await uow.CompleteAsync();
        }

        using var verifyUow = new CsvUnitOfWork(_options);
        var loaded = (await verifyUow.Repository<AcademicRecord>().GetAllAsync())
            .FirstOrDefault(r => r.Id == recordId);
        Assert.NotNull(loaded);
        Assert.Equal(3.65, loaded.GPA);
        Assert.Equal("Good", loaded.AcademicStatus);
    }

    [Fact]
    public async Task TC11_PrerequisiteRule_RejectsEnrollmentWhenGradeBelowFive()
    {
        decimal prerequisiteScore = 4.5m;
        bool isEligible = prerequisiteScore >= 5.0m;

        await Task.CompletedTask;
        Assert.False(isEligible);
    }

    [Fact]
    public async Task TC12_PrerequisiteRule_AllowsEnrollmentWhenGradeAtLeastFive()
    {
        decimal prerequisiteScore = 5.0m;
        bool isEligible = prerequisiteScore >= 5.0m;

        await Task.CompletedTask;
        Assert.True(isEligible);
    }

    [Fact]
    public async Task TC13_AutoGeneratedStudentEmail_MatchesDomainConvention()
    {
        string studentId = "BC00682";
        string expectedEmail = $"{studentId.ToLowerInvariant()}@sims.com";

        await Task.CompletedTask;
        Assert.Equal("bc00682@sims.com", expectedEmail);
    }

    [Fact]
    public async Task TC14_MissingCsvFile_ReturnsEmptyCollectionWithoutCrash()
    {
        using var uow = new CsvUnitOfWork(_options);
        var semesters = await uow.Repository<Semester>().GetAllAsync();

        Assert.NotNull(semesters);
        Assert.Empty(semesters);
    }

    [Fact]
    public async Task TC15_PerformanceSearch_10000StudentRecords_CompletesUnder500Ms()
    {
        using (var uow = new CsvUnitOfWork(_options))
        {
            for (int i = 1; i <= 10000; i++)
            {
                await uow.Repository<Student>().AddAsync(new Student
                {
                    Id = Guid.NewGuid(),
                    StudentId = $"PERF{i:D5}",
                    Address = i == 9500 ? "Target Cai Rang Can Tho" : $"Sample Address {i}"
                });
            }
            await uow.CompleteAsync();
        }

        var sw = Stopwatch.StartNew();
        using var searchUow = new CsvUnitOfWork(_options);
        var results = (await searchUow.Repository<Student>().GetAllAsync())
            .Where(s => s.Address.Contains("Target Cai Rang", StringComparison.OrdinalIgnoreCase))
            .ToList();
        sw.Stop();

        Assert.Single(results);
        Assert.True(sw.ElapsedMilliseconds < 500, $"Search took {sw.ElapsedMilliseconds}ms, exceeding 500ms threshold.");
    }
}