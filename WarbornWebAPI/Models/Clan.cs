namespace WarbornWebAPI.Models
{
    
    public class Clan
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int LeaderId { get; set; }
        public string ClanRank { get; set; } = "Unranked";
        public string? Description { get; set; }
        public DateTime CreateAt { get; set; } = DateTime.UtcNow;
    }
}