using System.ComponentModel.DataAnnotations;

namespace StoreApp.Models
{
    public class ContactViewModel
    {
        [Required(ErrorMessage = "Lütfen adınızı ve soyadınızı girin.")]
        [StringLength(120)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Lütfen e-posta adresinizi girin.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
        [StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [StringLength(30)]
        public string Phone { get; set; } = string.Empty;

        [StringLength(150)]
        public string Subject { get; set; } = string.Empty;

        [Required(ErrorMessage = "Lütfen mesajınızı girin.")]
        [StringLength(2000)]
        public string Message { get; set; } = string.Empty;
    }
}
