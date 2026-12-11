using System.ComponentModel.DataAnnotations;

namespace WarbornWebAPI.DTOs
{
    public class UpdateMemberDto
    {
        [Required]
        [MaxLength(50)]
        public string DuelRank { get; set; } = string.Empty;
    }
}
