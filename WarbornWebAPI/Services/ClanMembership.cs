using WarbornWebAPI.Models;

namespace WarbornWebAPI.Services
{
    public static class ClanMembership
    {
        public static void Join(Member member, Clan clan, string role)
        {
            member.ClanId = clan.Id;
            member.ClanName = clan.Name;
            member.ClanRole = role;
        }

        public static void Clear(Member member)
        {
            member.ClanId = null;
            member.ClanName = null;
            member.ClanRole = string.Empty;
        }
    }
}
