using System.ComponentModel.DataAnnotations;
using WarbornWebAPI.Common;

namespace WarbornWebAPI.DTOs
{
    public class RegisterDto
    {
        [Required]
        [MaxLength(50)]
        public string Name { get; set; } = string.Empty;

        private string _email = string.Empty;

        [Required]
        [EmailAddress]
        [MaxLength(254)]
        public string Email
        {
            get => _email;
            set => _email = EmailNormalizer.Normalize(value);
        }

        [Required]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters.")]
        [MaxUtf8ByteLength(72, ErrorMessage = "Password is too long.")]
        public string Password { get; set; } = string.Empty;
    }
}
