using System.ComponentModel.DataAnnotations;

namespace WarbornWebAPI.DTOs
{
    public class UpdateMemberDto
    {
        [Required]
        public string DuelRank { get; set; } = string.Empty;
    }
}
