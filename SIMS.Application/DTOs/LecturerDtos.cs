using System.ComponentModel.DataAnnotations;

namespace SIMS.Application.DTOs;

public class LecturerFilter
{
    public string? Search { get; set; }        // Search by faculty code, full name, or email
    public Guid? DepartmentId { get; set; }    // Filter by department
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class LecturerDto
{
    public Guid Id { get; set; }
    public string FacultyCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public int CourseCount { get; set; }
}

public class CreateLecturerDto
{
    [Required(ErrorMessage = "Please enter the email address")]
    [EmailAddress(ErrorMessage = "Invalid email address")]
    [Display(Name = "Login Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the first name")]
    [StringLength(50, ErrorMessage = "First name cannot exceed 50 characters")]
    [Display(Name = "First Name")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the last name")]
    [StringLength(50, ErrorMessage = "Last name cannot exceed 50 characters")]
    [Display(Name = "Last Name")]
    public string LastName { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Invalid phone number")]
    [Display(Name = "Phone Number")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Please enter the faculty ID")]
    [StringLength(20, ErrorMessage = "Faculty ID cannot exceed 20 characters")]
    [Display(Name = "Faculty ID")]
    public string FacultyCode { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Academic rank/title cannot exceed 50 characters")]
    [Display(Name = "Academic Rank / Title")]
    public string? Title { get; set; }

    [Required(ErrorMessage = "Please enter the hire date")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Hire Date")]
    public DateTime HireDate { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Please select a department")]
    [Display(Name = "Department")]
    public Guid? DepartmentId { get; set; }

    [Required(ErrorMessage = "Please enter a password")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters")]
    [DataType(DataType.Password)]
    [Display(Name = "Initial Password")]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Confirmation password does not match")]
    [Display(Name = "Confirm Password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class UpdateLecturerDto
{
    public Guid Id { get; set; }

    // Display-only; cannot be edited (email serves as the login username)
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the first name")]
    [StringLength(50, ErrorMessage = "First name cannot exceed 50 characters")]
    [Display(Name = "First Name")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the last name")]
    [StringLength(50, ErrorMessage = "Last name cannot exceed 50 characters")]
    [Display(Name = "Last Name")]
    public string LastName { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Invalid phone number")]
    [Display(Name = "Phone Number")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Please enter the faculty ID")]
    [StringLength(20, ErrorMessage = "Faculty ID cannot exceed 20 characters")]
    [Display(Name = "Faculty ID")]
    public string FacultyCode { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Academic rank/title cannot exceed 50 characters")]
    [Display(Name = "Academic Rank / Title")]
    public string? Title { get; set; }

    [Required(ErrorMessage = "Please enter the hire date")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Hire Date")]
    public DateTime HireDate { get; set; }

    [Required(ErrorMessage = "Please select a department")]
    [Display(Name = "Department")]
    public Guid? DepartmentId { get; set; }
}

public class LecturerCourseDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int Credits { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
}

public class LecturerDetailDto
{
    public Guid Id { get; set; }
    public string FacultyCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string? Title { get; set; }
    public DateTime HireDate { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public List<LecturerCourseDto> Courses { get; set; } = new();
}