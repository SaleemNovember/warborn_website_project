namespace WarbornWebAPI.DTOs
{
    public sealed record ClanResponse(
        int Id,
        string Name,
        int LeaderId,
        string ClanRank,
        string? Description,
        DateTime CreateAt);
}
