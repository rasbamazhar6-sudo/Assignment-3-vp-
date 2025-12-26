using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LeaveManagementSystem.Models
{
    public class EmployeeModel
    {
        [Key]
        public int EmployeeId { get; set; }

        [Required]
        [Display(Name = "Full Name")]
        public string? Name { get; set; }

        [Required]
        [Display(Name = "CNIC")]
        public string? CNIC { get; set; }

        [Required, EmailAddress]
        [Display(Name = "Email Address")]
        public string? Email { get; set; }

        [Display(Name = "Department")]
        public string? Department { get; set; }

        [Display(Name = "Designation")]
        public string? Designation { get; set; }

        [Display(Name = "Active Status")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "User ID")]
        public string? IdentityUserId { get; set; }

        // Navigation property
        public virtual ICollection<LeaveModel>? Leaves { get; set; }
    }
}
