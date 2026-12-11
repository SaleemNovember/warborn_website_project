using System.Text.Json;

namespace WarbornWebAPI.Common
{
    public static class AuthRateLimiting
    {
        public const string PolicyName = "auth";
        public const string EmailItemKey = "warborn.auth.email";

        public static string GetPartitionKey(HttpContext context)
        {
            var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var email = context.Items.TryGetValue(EmailItemKey, out var value) && value is string text
                ? text
                : string.Empty;

            return $"{ip}|{email}";
        }

        public static string ExtractEmail(ReadOnlyMemory<byte> body)
        {
            try
            {
                using var document = JsonDocument.Parse(body);

                if (document.RootElement.ValueKind != JsonValueKind.Object)
                    return string.Empty;

                foreach (var property in document.RootElement.EnumerateObject())
                {
                    if (property.Name.Equals("email", StringComparison.OrdinalIgnoreCase) &&
                        property.Value.ValueKind == JsonValueKind.String)
                    {
                        return EmailNormalizer.Normalize(property.Value.GetString());
                    }
                }
            }
            catch (JsonException)
            {
            }

            return string.Empty;
        }
    }
}
