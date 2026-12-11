namespace WarbornWebAPI.DTOs
{
    public sealed record LoginResponse(
        string Token,
        string Name,
        string Role,
        string DuelRank,
        int? ClanId,
        string? ClanName,
        string? ClanRole,
        DateTime CreateAt);
}
