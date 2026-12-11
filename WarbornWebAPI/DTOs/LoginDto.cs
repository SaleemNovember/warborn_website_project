using System.ComponentModel.DataAnnotations;
using WarbornWebAPI.Common;

namespace WarbornWebAPI.DTOs
{
    public class LoginDto
    {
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
        public string Password { get; set; } = string.Empty;
    }
}
