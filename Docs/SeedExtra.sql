USE [SIMSDb];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

BEGIN TRANSACTION;

DECLARE @AdminRoleId nvarchar(450) = (SELECT TOP 1 [Id] FROM [AspNetRoles] WHERE [NormalizedName] = N'ADMINISTRATOR');
DECLARE @FacultyRoleId nvarchar(450) = (SELECT TOP 1 [Id] FROM [AspNetRoles] WHERE [NormalizedName] = N'FACULTY');
DECLARE @StudentRoleId nvarchar(450) = (SELECT TOP 1 [Id] FROM [AspNetRoles] WHERE [NormalizedName] = N'STUDENT');

IF @AdminRoleId IS NULL OR @FacultyRoleId IS NULL OR @StudentRoleId IS NULL
    THROW 50001, N'AspNetRoles missing. Run SeedData.sql first.', 1;

IF NOT EXISTS (SELECT 1 FROM [Departments] WHERE [Code] = N'BA' AND [IsDeleted] = 0)
    INSERT INTO [Departments] ([Id], [Code], [Name], [Description], [CreatedAt], [IsDeleted])
    VALUES (NEWID(), N'BA', N'Business Administration', N'Khoa Quản trị Kinh doanh', SYSUTCDATETIME(), 0);

IF NOT EXISTS (SELECT 1 FROM [Departments] WHERE [Code] = N'GD' AND [IsDeleted] = 0)
    INSERT INTO [Departments] ([Id], [Code], [Name], [Description], [CreatedAt], [IsDeleted])
    VALUES (NEWID(), N'GD', N'Graphic Design', N'Khoa Thiết kế Đồ họa', SYSUTCDATETIME(), 0);

DECLARE @Dept TABLE ([Code] nvarchar(20) NOT NULL PRIMARY KEY, [Id] uniqueidentifier NOT NULL);
INSERT INTO @Dept ([Code], [Id])
SELECT [Code], [Id]
FROM (
    SELECT [Code], [Id], ROW_NUMBER() OVER (PARTITION BY [Code] ORDER BY [CreatedAt], [Id]) AS [Rn]
    FROM [Departments]
    WHERE [IsDeleted] = 0 AND [Code] IN (N'SE', N'BA', N'GD')
) d
WHERE [Rn] = 1;

IF NOT EXISTS (SELECT 1 FROM @Dept WHERE [Code] = N'SE')
    THROW 50002, N'Department SE missing. Run SeedData.sql first.', 1;

DECLARE @AdminHash nvarchar(max) = N'AQAAAAIAAYagAAAAEIi64bD8W+3Cuk71LqC7Dlgy1lVSvmOJbexVQ7/XGKPQriFTaD886qY1f+qMAcGWWw==';
DECLARE @FacultyHash nvarchar(max) = N'AQAAAAIAAYagAAAAEPIOAA5BRUywSFnrVOqceJnE14sZ2SO9I1bwmQTkqj8u2X0+djj08+i7rAE2qgY6hw==';
DECLARE @StudentHash nvarchar(max) = N'AQAAAAIAAYagAAAAELIniSy4SezZrw/dT4Wwk82FSzYdONG5busQpZz14E1JxKT1OUJ5OXqeAR2m7Dt7+w==';

DECLARE @Users TABLE (
    [Email] nvarchar(256) NOT NULL PRIMARY KEY,
    [FirstName] nvarchar(100) NOT NULL,
    [LastName] nvarchar(100) NOT NULL,
    [PasswordHash] nvarchar(max) NOT NULL,
    [RoleId] nvarchar(450) NOT NULL
);

INSERT INTO @Users ([Email], [FirstName], [LastName], [PasswordHash], [RoleId]) VALUES
(N'admin@sims.com', N'System', N'Admin', @AdminHash, @AdminRoleId),
(N'faculty@sims.com', N'John', N'Doe', @FacultyHash, @FacultyRoleId),
(N'faculty2@sims.com', N'Alice', N'Wong', @FacultyHash, @FacultyRoleId),
(N'faculty3@sims.com', N'Bob', N'Smith', @FacultyHash, @FacultyRoleId),
(N'student@sims.com', N'Jane', N'Smith', @StudentHash, @StudentRoleId),
(N'se11111@sims.com', N'Nguyen', N'Van A', @StudentHash, @StudentRoleId),
(N'se22222@sims.com', N'Tran', N'Thi B', @StudentHash, @StudentRoleId),
(N'se33333@sims.com', N'Le', N'Hoang C', @StudentHash, @StudentRoleId),
(N'se44444@sims.com', N'Pham', N'Minh D', @StudentHash, @StudentRoleId),
(N'ba55555@sims.com', N'Vo', N'Thi E', @StudentHash, @StudentRoleId),
(N'ba66666@sims.com', N'Dang', N'Khoa', @StudentHash, @StudentRoleId),
(N'ba77777@sims.com', N'Bui', N'Ngoc', @StudentHash, @StudentRoleId),
(N'gd88888@sims.com', N'Ho', N'Tuan', @StudentHash, @StudentRoleId),
(N'gd99999@sims.com', N'Do', N'Quyen', @StudentHash, @StudentRoleId);

INSERT INTO [AspNetUsers] (
    [Id], [FirstName], [LastName], [IsActive], [CreatedAt],
    [UserName], [NormalizedUserName], [Email], [NormalizedEmail], [EmailConfirmed],
    [PasswordHash], [SecurityStamp], [ConcurrencyStamp],
    [PhoneNumber], [PhoneNumberConfirmed], [TwoFactorEnabled], [LockoutEnd], [LockoutEnabled], [AccessFailedCount]
)
SELECT
    CONVERT(nvarchar(450), NEWID()),
    u.[FirstName],
    u.[LastName],
    1,
    SYSUTCDATETIME(),
    u.[Email],
    UPPER(u.[Email]),
    u.[Email],
    UPPER(u.[Email]),
    1,
    u.[PasswordHash],
    UPPER(REPLACE(CONVERT(nvarchar(36), NEWID()), N'-', N'')),
    CONVERT(nvarchar(36), NEWID()),
    NULL,
    0,
    0,
    NULL,
    1,
    0
FROM @Users u
WHERE NOT EXISTS (
    SELECT 1 FROM [AspNetUsers] a WHERE a.[NormalizedEmail] = UPPER(u.[Email])
);

INSERT INTO [AspNetUserRoles] ([UserId], [RoleId])
SELECT a.[Id], u.[RoleId]
FROM @Users u
INNER JOIN [AspNetUsers] a ON a.[NormalizedEmail] = UPPER(u.[Email])
WHERE NOT EXISTS (
    SELECT 1 FROM [AspNetUserRoles] ur WHERE ur.[UserId] = a.[Id] AND ur.[RoleId] = u.[RoleId]
);

DECLARE @FacultySeed TABLE (
    [Email] nvarchar(256) NOT NULL,
    [FacultyCode] nvarchar(20) NOT NULL,
    [DeptCode] nvarchar(20) NOT NULL
);

INSERT INTO @FacultySeed ([Email], [FacultyCode], [DeptCode]) VALUES
(N'faculty@sims.com', N'F123', N'SE'),
(N'faculty2@sims.com', N'F124', N'BA'),
(N'faculty3@sims.com', N'F125', N'GD');

INSERT INTO [Faculties] ([Id], [UserId], [FacultyId], [Title], [HireDate], [DepartmentId], [CreatedAt], [IsDeleted])
SELECT NEWID(), a.[Id], f.[FacultyCode], N'Dr', '2021-01-15', d.[Id], SYSUTCDATETIME(), 0
FROM @FacultySeed f
INNER JOIN [AspNetUsers] a ON a.[NormalizedEmail] = UPPER(f.[Email])
INNER JOIN @Dept d ON d.[Code] = f.[DeptCode]
WHERE NOT EXISTS (
    SELECT 1 FROM [Faculties] x WHERE x.[FacultyId] = f.[FacultyCode] AND x.[IsDeleted] = 0
);

DECLARE @StudentSeed TABLE (
    [Email] nvarchar(256) NOT NULL,
    [StudentCode] nvarchar(20) NOT NULL,
    [DeptCode] nvarchar(20) NOT NULL
);

INSERT INTO @StudentSeed ([Email], [StudentCode], [DeptCode]) VALUES
(N'student@sims.com', N'SE12345', N'SE'),
(N'se11111@sims.com', N'SE11111', N'SE'),
(N'se22222@sims.com', N'SE22222', N'SE'),
(N'se33333@sims.com', N'SE33333', N'SE'),
(N'se44444@sims.com', N'SE44444', N'SE'),
(N'ba55555@sims.com', N'BA55555', N'BA'),
(N'ba66666@sims.com', N'BA66666', N'BA'),
(N'ba77777@sims.com', N'BA77777', N'BA'),
(N'gd88888@sims.com', N'GD88888', N'GD'),
(N'gd99999@sims.com', N'GD99999', N'GD');

INSERT INTO [Students] ([Id], [UserId], [StudentId], [DateOfBirth], [Address], [EnrollmentDate], [DepartmentId], [CreatedAt], [IsDeleted])
SELECT NEWID(), a.[Id], s.[StudentCode], '2002-01-01', N'Vietnam', '2025-09-01', d.[Id], SYSUTCDATETIME(), 0
FROM @StudentSeed s
INNER JOIN [AspNetUsers] a ON a.[NormalizedEmail] = UPPER(s.[Email])
INNER JOIN @Dept d ON d.[Code] = s.[DeptCode]
WHERE NOT EXISTS (
    SELECT 1 FROM [Students] x WHERE x.[StudentId] = s.[StudentCode] AND x.[IsDeleted] = 0
);

IF NOT EXISTS (SELECT 1 FROM [Courses] WHERE [Code] = N'PRN211' AND [IsDeleted] = 0)
    THROW 50003, N'Course PRN211 missing. Run SeedData.sql first.', 1;

DECLARE @CourseSeed TABLE (
    [Code] nvarchar(20) NOT NULL,
    [Title] nvarchar(300) NOT NULL,
    [Description] nvarchar(500) NOT NULL,
    [Credits] int NOT NULL,
    [DeptCode] nvarchar(20) NOT NULL,
    [FacultyCode] nvarchar(20) NOT NULL,
    [PrereqCode] nvarchar(20) NULL
);

INSERT INTO @CourseSeed ([Code], [Title], [Description], [Credits], [DeptCode], [FacultyCode], [PrereqCode]) VALUES
(N'PRJ301', N'Java Web Application', N'Lập trình ứng dụng web Java', 3, N'SE', N'F123', N'PRN211'),
(N'MGT101', N'Introduction to Management', N'Nhập môn quản trị', 3, N'BA', N'F124', NULL),
(N'MKT201', N'Marketing Principles', N'Nguyên lý marketing', 3, N'BA', N'F124', NULL),
(N'DSG101', N'Color Theory', N'Lý thuyết màu', 3, N'GD', N'F125', NULL);

INSERT INTO [Courses] ([Id], [Code], [Title], [Description], [Credits], [DepartmentId], [AssignedFacultyId], [PrerequisiteCourseId], [CreatedAt], [IsDeleted])
SELECT
    NEWID(),
    c.[Code],
    c.[Title],
    c.[Description],
    c.[Credits],
    d.[Id],
    fac.[Id],
    pre.[Id],
    SYSUTCDATETIME(),
    0
FROM @CourseSeed c
INNER JOIN @Dept d ON d.[Code] = c.[DeptCode]
INNER JOIN [Faculties] fac ON fac.[FacultyId] = c.[FacultyCode] AND fac.[IsDeleted] = 0
LEFT JOIN (
    SELECT [Code], [Id]
    FROM (
        SELECT [Code], [Id], ROW_NUMBER() OVER (PARTITION BY [Code] ORDER BY [CreatedAt], [Id]) AS [Rn]
        FROM [Courses]
        WHERE [IsDeleted] = 0
    ) x
    WHERE [Rn] = 1
) pre ON pre.[Code] = c.[PrereqCode]
WHERE NOT EXISTS (
    SELECT 1 FROM [Courses] existing WHERE existing.[Code] = c.[Code] AND existing.[IsDeleted] = 0
);

UPDATE c
SET [AssignedFacultyId] = fac.[Id], [UpdatedAt] = SYSUTCDATETIME()
FROM [Courses] c
INNER JOIN [Faculties] fac ON fac.[FacultyId] = N'F123' AND fac.[IsDeleted] = 0
WHERE c.[Code] = N'PRN211' AND c.[IsDeleted] = 0 AND c.[AssignedFacultyId] IS NULL;

IF NOT EXISTS (SELECT 1 FROM [Semesters] WHERE [Name] = N'Fall 2026' AND [IsDeleted] = 0)
    THROW 50004, N'Semester Fall 2026 missing. Run SeedData.sql first.', 1;

IF NOT EXISTS (SELECT 1 FROM [Semesters] WHERE [Name] = N'Spring 2026' AND [IsDeleted] = 0)
    INSERT INTO [Semesters] ([Id], [Name], [StartDate], [EndDate], [IsActive], [CreatedAt], [IsDeleted])
    VALUES (NEWID(), N'Spring 2026', '2026-01-01', '2026-05-31', 0, SYSUTCDATETIME(), 0);

DECLARE @EnrollSeed TABLE (
    [StudentCode] nvarchar(20) NOT NULL,
    [CourseCode] nvarchar(20) NOT NULL,
    [SemesterName] nvarchar(50) NOT NULL,
    [Grade] float NULL,
    [EnrollmentDate] datetime2 NOT NULL
);

INSERT INTO @EnrollSeed ([StudentCode], [CourseCode], [SemesterName], [Grade], [EnrollmentDate]) VALUES
(N'SE12345', N'PRN211', N'Fall 2026', NULL, '2026-09-01'),
(N'SE12345', N'PRJ301', N'Spring 2026', 8.0, '2026-01-15'),
(N'SE11111', N'PRN211', N'Fall 2026', NULL, '2026-09-01'),
(N'SE11111', N'PRJ301', N'Spring 2026', 8.5, '2026-01-15'),
(N'SE22222', N'PRN211', N'Fall 2026', NULL, '2026-09-01'),
(N'SE22222', N'PRJ301', N'Spring 2026', 7.5, '2026-01-15'),
(N'SE33333', N'PRN211', N'Fall 2026', NULL, '2026-09-01'),
(N'SE33333', N'PRJ301', N'Spring 2026', 6.5, '2026-01-15'),
(N'SE44444', N'PRN211', N'Fall 2026', NULL, '2026-09-01'),
(N'SE44444', N'PRJ301', N'Spring 2026', 9.0, '2026-01-15'),
(N'BA55555', N'MGT101', N'Fall 2026', NULL, '2026-09-01'),
(N'BA55555', N'MKT201', N'Spring 2026', 7.5, '2026-01-15'),
(N'BA66666', N'MGT101', N'Fall 2026', NULL, '2026-09-01'),
(N'BA66666', N'MKT201', N'Spring 2026', 5.5, '2026-01-15'),
(N'BA77777', N'MGT101', N'Fall 2026', NULL, '2026-09-01'),
(N'BA77777', N'MKT201', N'Spring 2026', 4.0, '2026-01-15'),
(N'GD88888', N'DSG101', N'Fall 2026', NULL, '2026-09-01'),
(N'GD99999', N'DSG101', N'Fall 2026', NULL, '2026-09-01');

INSERT INTO [Enrollments] ([Id], [StudentId], [CourseId], [SemesterId], [EnrollmentDate], [Grade], [CreatedAt], [IsDeleted])
SELECT NEWID(), s.[Id], c.[Id], sem.[Id], e.[EnrollmentDate], e.[Grade], SYSUTCDATETIME(), 0
FROM @EnrollSeed e
INNER JOIN [Students] s ON s.[StudentId] = e.[StudentCode] AND s.[IsDeleted] = 0
INNER JOIN (
    SELECT [Code], [Id]
    FROM (
        SELECT [Code], [Id], ROW_NUMBER() OVER (PARTITION BY [Code] ORDER BY [CreatedAt], [Id]) AS [Rn]
        FROM [Courses]
        WHERE [IsDeleted] = 0
    ) x
    WHERE [Rn] = 1
) c ON c.[Code] = e.[CourseCode]
INNER JOIN (
    SELECT [Name], [Id]
    FROM (
        SELECT [Name], [Id], ROW_NUMBER() OVER (PARTITION BY [Name] ORDER BY [CreatedAt], [Id]) AS [Rn]
        FROM [Semesters]
        WHERE [IsDeleted] = 0
    ) x
    WHERE [Rn] = 1
) sem ON sem.[Name] = e.[SemesterName]
WHERE NOT EXISTS (
    SELECT 1 FROM [Enrollments] en
    WHERE en.[StudentId] = s.[Id] AND en.[CourseId] = c.[Id] AND en.[SemesterId] = sem.[Id] AND en.[IsDeleted] = 0
);

INSERT INTO [AcademicRecords] ([Id], [StudentId], [SemesterId], [GPA], [CPA], [AcademicStatus], [CreatedAt], [IsDeleted])
SELECT
    NEWID(),
    en.[StudentId],
    en.[SemesterId],
    en.[Grade],
    en.[Grade],
    CASE WHEN en.[Grade] >= 7 THEN N'Good' WHEN en.[Grade] >= 5 THEN N'Warning' ELSE N'Probation' END,
    SYSUTCDATETIME(),
    0
FROM [Enrollments] en
INNER JOIN [Students] s ON s.[Id] = en.[StudentId] AND s.[IsDeleted] = 0
WHERE en.[Grade] IS NOT NULL
  AND en.[IsDeleted] = 0
  AND s.[StudentId] IN (N'SE12345', N'SE11111', N'SE22222', N'SE33333', N'SE44444', N'BA55555', N'BA66666', N'BA77777')
  AND NOT EXISTS (
      SELECT 1 FROM [AcademicRecords] ar
      WHERE ar.[StudentId] = en.[StudentId] AND ar.[SemesterId] = en.[SemesterId] AND ar.[IsDeleted] = 0
  );

COMMIT TRANSACTION;

PRINT 'Seed extra completed.';
GO
