using System.ComponentModel.DataAnnotations;

namespace Queuing.Models
{
    public class UserManagementViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Username is required")]
        [StringLength(50, ErrorMessage = "Username cannot exceed 50 characters")]
        public string Username { get; set; } = null!;

        [StringLength(100, MinimumLength = 3, ErrorMessage = "Password must be at least 3 characters")]
        [DataType(DataType.Password)]
        public string? Password { get; set; }

        [Required(ErrorMessage = "First name is required")]
        [StringLength(50, ErrorMessage = "First name cannot exceed 50 characters")]
        public string Firstname { get; set; } = null!;

        [StringLength(50, ErrorMessage = "Middle name cannot exceed 50 characters")]
        public string? Middlename { get; set; }

        [Required(ErrorMessage = "Last name is required")]
        [StringLength(50, ErrorMessage = "Last name cannot exceed 50 characters")]
        public string Lastname { get; set; } = null!;

        public int? TerminalId { get; set; }
        public string? TerminalName { get; set; }

        public int? UserLevel { get; set; }

        [Required(ErrorMessage = "Department is required")]
        public int? DepartmentId { get; set; }
    }

    public class ResetPasswordViewModel
    {
        public int UserId { get; set; }

        [Required(ErrorMessage = "New password is required")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Password must be at least 3 characters")]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = null!;
    }
}