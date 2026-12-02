using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LostAndFound.Models
{
    [Table("Users")]
    public class User
    {
        [Key]
        public int UserId { get; set; }

        [Required(ErrorMessage = "Full name is required")]
        [StringLength(50, ErrorMessage = "Full name cannot exceed 50 characters")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Student ID is required")]
        [StringLength(50, ErrorMessage = "Student ID cannot exceed 50 characters")]
        [Index("IX_StudentId", IsUnique = true)]
        [Display(Name = "Student ID")]
        public string StudentId { get; set; }

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Please enter a valid email")]
        [StringLength(150)]
        public string Email { get; set; }

        [NotMapped]
        [Required(ErrorMessage = "Please confirm your email")]
        [EmailAddress(ErrorMessage = "Please enter a valid email")]
        [Display(Name = "Confirm Email")]
        [Compare("Email", ErrorMessage = "Emails do not match")]
        public string ConfirmEmail { get; set; }

        [StringLength(100)]
        [Display(Name = "Username")]
        public string UserName { get; set; }

        // Plain-text password from the registration form only. Never stored.
        [NotMapped]
        [Required(ErrorMessage = "Password is required")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; }

        // Salted PBKDF2 hash (see Infrastructure/PasswordHasher). This is what the database stores.
        [StringLength(256)]
        public string PasswordHash { get; set; }

        [NotMapped]
        [Required(ErrorMessage = "Confirm password is required")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm Password")]
        [Compare("Password", ErrorMessage = "Passwords do not match")]
        public string ConfirmPassword { get; set; }

        [StringLength(20)]
        [Display(Name = "Role")]
        public string Role { get; set; }
    }
}
