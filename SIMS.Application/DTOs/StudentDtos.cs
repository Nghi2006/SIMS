using System.ComponentModel.DataAnnotations;

namespace SIMS.Application.DTOs;

public class StudentFilter
{
    public string? Search { get; set; }        // Student ID, full name, or email
    public Guid? DepartmentId { get; set; }    // Filter by department
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class StudentDto
{
    public Guid Id { get; set; }
    public string StudentId { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string Address { get; set; } = string.Empty;
    public Guid DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;

    public string FullName => $"{FirstName} {LastName}".Trim();
}

public class CreateStudentDto
{
    [Required(ErrorMessage = "Please enter the student ID")]
    [StringLength(20, ErrorMessage = "Student ID cannot exceed 20 characters")]
    [Display(Name = "Student ID")]
    public string StudentId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the first name")]
    [StringLength(50, ErrorMessage = "First name cannot exceed 50 characters")]
    [Display(Name = "First Name")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the last/middle name")]
    [StringLength(50, ErrorMessage = "Last/middle name cannot exceed 50 characters")]
    [Display(Name = "Last Name")]
    public string LastName { get; set; } = string.Empty;

    // Leave blank to auto-generate: <student ID>@sims.com
    [EmailAddress(ErrorMessage = "Invalid email address")]
    [Display(Name = "Login Email")]
    public string? Email { get; set; }

    [Phone(ErrorMessage = "Invalid phone number")]
    [Display(Name = "Phone Number")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Please enter the date of birth")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Date of Birth")]
    public DateTime? DateOfBirth { get; set; }

    [StringLength(200, ErrorMessage = "Address cannot exceed 200 characters")]
    [Display(Name = "Address")]
    public string? Address { get; set; }

    [Required(ErrorMessage = "Please select a department")]
    [Display(Name = "Department")]
    public Guid? DepartmentId { get; set; }

    [Required(ErrorMessage = "Please enter an initial password")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters")]
    [DataType(DataType.Password)]
    [Display(Name = "Initial Password")]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Confirmation password does not match")]
    [Display(Name = "Confirm Password")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class UpdateStudentDto
{
    public Guid Id { get; set; }

    // Display-only; cannot be edited
    public string StudentId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the first name")]
    [StringLength(50, ErrorMessage = "First name cannot exceed 50 characters")]
    [Display(Name = "First Name")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the last/middle name")]
    [StringLength(50, ErrorMessage = "Last/middle name cannot exceed 50 characters")]
    [Display(Name = "Last Name")]
    public string LastName { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Invalid phone number")]
    [Display(Name = "Phone Number")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Please enter the date of birth")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Date of Birth")]
    public DateTime? DateOfBirth { get; set; }

    [StringLength(200, ErrorMessage = "Address cannot exceed 200 characters")]
    [Display(Name = "Address")]
    public string? Address { get; set; }

    [Required(ErrorMessage = "Please select a department")]
    [Display(Name = "Department")]
    public Guid? DepartmentId { get; set; }
}