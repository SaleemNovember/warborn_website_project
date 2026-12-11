using WarbornWebAPI.Common;
using WarbornWebAPI.Models;

namespace WarbornWebAPI.Services
{
    public static class ClanMembership
    {
        public static void Clear(Member member)
        {
            member.ClanId = null;
            member.ClanName = null;
            member.ClanRole = ClanRoles.Militia;
        }
    }
}
