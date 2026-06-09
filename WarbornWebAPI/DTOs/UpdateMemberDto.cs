namespace WarbornWebAPI.DTOs
{
    public class UpdateMemberDto
    {
        public int? ClanId { get; set; }
        public string? ClanName { get; set; }
        public string? DuelRank { get; set; }
        public string? ClanRole { get; set; }
    }
}
