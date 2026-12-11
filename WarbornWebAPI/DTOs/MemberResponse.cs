namespace WarbornWebAPI.DTOs
{
    public sealed record MemberResponse(
        int Id,
        string Name,
        string DuelRank,
        int? ClanId,
        string? ClanName,
        string ClanRole,
        string Role,
        DateTime CreateAt);
}
