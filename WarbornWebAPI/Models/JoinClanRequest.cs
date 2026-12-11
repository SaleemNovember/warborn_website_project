using WarbornWebAPI.Common;

namespace WarbornWebAPI.Models
{
    public class JoinClanRequest
    {
        public int Id { get; set; }
        public int ClanId { get; set; }
        public int MemberId { get; set; }
        public string Status { get; set; } = JoinRequestStatuses.Pending;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
