using Microsoft.EntityFrameworkCore;
using WarbornWebAPI.Data;
using WarbornWebAPI.Models;

namespace WarbornWebAPI.Services
{
    public static class ClanCascade
    {
        public static async Task RemoveAsync(AppDbContext db, Clan clan, CancellationToken cancellationToken = default)
        {
            var members = await db.Members
                .Where(m => m.ClanId == clan.Id)
                .ToListAsync(cancellationToken);

            foreach (var member in members)
            {
                ClanMembership.Clear(member);
            }

            var joinRequests = await db.JoinClanRequests
                .Where(j => j.ClanId == clan.Id)
                .ToListAsync(cancellationToken);

            db.JoinClanRequests.RemoveRange(joinRequests);
            db.Clans.Remove(clan);
        }
    }
}
