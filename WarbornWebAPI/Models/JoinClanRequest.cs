using WarbornWebAPI.Common;

namespace WarbornWebAPI.Models
{
    public class JoinClanRequest
    {
        public int Id { get; set; }
        public int ClanId { get; set; }
        public int MemberId { get; set; }
        public string Status { get; set; } = JoinRequestStatuses.Pending;

        // Stored generated column: 1 for Pending, NULL otherwise. A unique index on
        // (ClanId, MemberId, PendingMarker) allows multiple NULLs, so history is kept
        // while only one Pending request per pair can exist.
        public int? PendingMarker { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
