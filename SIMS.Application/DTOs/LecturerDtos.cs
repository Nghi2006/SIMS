using System.ComponentModel.DataAnnotations;

namespace SIMS.Application.DTOs;

public class LecturerFilter
{
    public string? Search { get; set; }        // tìm theo mã, họ tên hoặc email
    public Guid? DepartmentId { get; set; }    // lọc theo khoa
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
    [Required(ErrorMessage = "Vui lòng nhập email")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    [Display(Name = "Email đăng nhập")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên")]
    [StringLength(50, ErrorMessage = "Tên tối đa 50 ký tự")]
    [Display(Name = "Tên (First name)")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập họ")]
    [StringLength(50, ErrorMessage = "Họ tối đa 50 ký tự")]
    [Display(Name = "Họ (Last name)")]
    public string LastName { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
    [Display(Name = "Số điện thoại")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã giảng viên")]
    [StringLength(20, ErrorMessage = "Mã giảng viên tối đa 20 ký tự")]
    [Display(Name = "Mã giảng viên")]
    public string FacultyCode { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Học hàm / học vị tối đa 50 ký tự")]
    [Display(Name = "Học hàm / học vị")]
    public string? Title { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập ngày vào làm")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Ngày vào làm")]
    public DateTime HireDate { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Vui lòng chọn khoa")]
    [Display(Name = "Khoa")]
    public Guid? DepartmentId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu phải từ 6 ký tự")]
    [DataType(DataType.Password)]
    [Display(Name = "Mật khẩu ban đầu")]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận không khớp")]
    [Display(Name = "Xác nhận mật khẩu")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class UpdateLecturerDto
{
    public Guid Id { get; set; }

    // Chỉ để hiển thị, không cho sửa (email là tên đăng nhập)
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tên")]
    [StringLength(50, ErrorMessage = "Tên tối đa 50 ký tự")]
    [Display(Name = "Tên (First name)")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập họ")]
    [StringLength(50, ErrorMessage = "Họ tối đa 50 ký tự")]
    [Display(Name = "Họ (Last name)")]
    public string LastName { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
    [Display(Name = "Số điện thoại")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã giảng viên")]
    [StringLength(20, ErrorMessage = "Mã giảng viên tối đa 20 ký tự")]
    [Display(Name = "Mã giảng viên")]
    public string FacultyCode { get; set; } = string.Empty;

    [StringLength(50, ErrorMessage = "Học hàm / học vị tối đa 50 ký tự")]
    [Display(Name = "Học hàm / học vị")]
    public string? Title { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập ngày vào làm")]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Ngày vào làm")]
    public DateTime HireDate { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn khoa")]
    [Display(Name = "Khoa")]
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