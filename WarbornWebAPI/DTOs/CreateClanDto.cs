using System.ComponentModel.DataAnnotations;

namespace WarbornWebAPI.DTOs
{
    public class CreateClanDto
    {
        [Required]
        [MaxLength(50)]
        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }
    }
}
