using System.ComponentModel.DataAnnotations;

namespace StoreApp.Models
{
    public class User
    {
        public int Id { get; set; }

        [Required]
        [StringLength(60)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        public string PasswordHash { get; set; } = string.Empty;

        [StringLength(120)]
        public string? FullName { get; set; }

        [StringLength(150)]
        [EmailAddress]
        public string? Email { get; set; }

        [Required]
        [StringLength(30)]
        public string Role { get; set; } = "Customer";

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? LastLoginAt { get; set; }

        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }
}
