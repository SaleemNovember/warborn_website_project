namespace WarbornWebAPI.Common
{
    public static class EmailNormalizer
    {
        public static string Normalize(string? email)
        {
            return email?.Trim().ToLowerInvariant() ?? string.Empty;
        }
    }
}
