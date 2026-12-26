using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Grula.PricingIntelligencePlatform.Sdk.Webhooks;

/// <summary>
/// Checks that a webhook notification really comes from Grula, and reads it.
/// Pass the raw request body exactly as received; do not parse and re-serialize it first.
/// </summary>
public static class WebhookSignatureVerifier
{
    public const string IdHeader = "Grula-Webhook-Id";
    public const string TimestampHeader = "Grula-Webhook-Timestamp";
    public const string SignatureHeader = "Grula-Webhook-Signature";

    public static readonly TimeSpan DefaultTolerance = TimeSpan.FromMinutes(5);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// True when the signature matches the body and the timestamp is within <paramref name="tolerance"/> (5 minutes by default)
    /// of <paramref name="now"/> (the current time by default). The check is constant-time.
    /// </summary>
    /// <param name="secret">The endpoint's signing secret (starts with <c>whsec_</c>).</param>
    /// <param name="timestampHeader">The value of the <c>Grula-Webhook-Timestamp</c> header.</param>
    /// <param name="signatureHeader">The value of the <c>Grula-Webhook-Signature</c> header.</param>
    /// <param name="body">The raw request body.</param>
    public static bool Verify(string secret, string? timestampHeader, string? signatureHeader, string body, DateTimeOffset? now = null, TimeSpan? tolerance = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(secret);
        ArgumentNullException.ThrowIfNull(body);

        if (string.IsNullOrWhiteSpace(signatureHeader) || !long.TryParse(timestampHeader, out var timestamp))
        {
            return false;
        }

        DateTimeOffset sentAt;
        try
        {
            sentAt = DateTimeOffset.FromUnixTimeSeconds(timestamp);
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }

        var allowed = tolerance ?? DefaultTolerance;
        var age = (now ?? DateTimeOffset.UtcNow) - sentAt;

        if (age > allowed || age < -allowed)
        {
            return false;
        }

        var expected = Encoding.UTF8.GetBytes(Sign(secret, timestamp, body));

        // The header can carry several signatures separated by spaces, for example while a secret is being rotated.
        return signatureHeader
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Any(candidate => CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(candidate), expected));
    }

    /// <summary>Verifies the notification and reads it. Throws <see cref="WebhookVerificationException"/> when it is not genuine.</summary>
    public static PricingChangedNotification Parse(string secret, string? timestampHeader, string? signatureHeader, string body, DateTimeOffset? now = null, TimeSpan? tolerance = null)
    {
        if (!Verify(secret, timestampHeader, signatureHeader, body, now, tolerance))
        {
            throw new WebhookVerificationException("The webhook signature is missing, wrong or too old.");
        }

        return JsonSerializer.Deserialize<PricingChangedNotification>(body, JsonOptions)
            ?? throw new WebhookVerificationException("The webhook body is empty.");
    }

    /// <summary>The signature Grula would send for this timestamp and body. Useful in your own tests.</summary>
    public static string Sign(string secret, long timestamp, string body)
    {
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{timestamp}.{body}"));
        return $"v1={Convert.ToHexString(hash).ToLowerInvariant()}";
    }
}

public sealed class WebhookVerificationException(string message) : Exception(message);
