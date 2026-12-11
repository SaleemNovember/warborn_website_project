using WarbornWebAPI.Common;

namespace WarbornWebAPI.Models
{
    public class Member
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Role { get; set; } = MemberRoles.User;
        public int? ClanId { get; set; }
        public string? ClanName {get; set; }
        public string ClanRole { get; set; } = string.Empty;
        public string DuelRank { get; set; } = Ranks.Unranked;
        public DateTime CreateAt { get; set; } = DateTime.UtcNow;
    }
}
