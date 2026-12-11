namespace WarbornWebAPI.DTOs
{
    public sealed record JoinClanRequestResponse(
        int Id,
        int ClanId,
        int MemberId,
        string MemberName,
        string DuelRank,
        DateTime CreatedAt);
}
