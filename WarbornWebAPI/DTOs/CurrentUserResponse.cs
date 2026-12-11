namespace WarbornWebAPI.DTOs
{
    public sealed record CurrentUserResponse(
        int Id,
        string Name,
        string Email,
        string Role,
        string DuelRank,
        int? ClanId,
        string? ClanName,
        string? ClanRole,
        DateTime CreateAt);
}
