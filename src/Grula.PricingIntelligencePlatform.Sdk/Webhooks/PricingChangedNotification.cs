namespace Grula.PricingIntelligencePlatform.Sdk.Webhooks;

/// <summary>
/// What Grula sends when an environment's pricing data changed in a way that can change the prices it returns.
/// It never carries prices: when <see cref="PricingVersion"/> is higher than the one you last saw, drop what you cached
/// (all of it, or the part named by <see cref="Kinds"/>) and look prices up again when you need them.
/// </summary>
public sealed class PricingChangedNotification
{
    /// <summary>Identifies the notification. Grula sends at least once, so ignore an ID you have already handled.</summary>
    public Guid Id { get; set; }

    /// <summary><c>pricing.changed</c>, or <c>webhook.test</c> for a test notification (whose version is 0).</summary>
    public string Type { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public Guid EnvironmentId { get; set; }

    /// <summary>The newest Pricing Version this notification covers. Notifications can arrive out of order: keep the highest you have seen.</summary>
    public long PricingVersion { get; set; }

    /// <summary>What changed: <c>pricingPolicies</c>, <c>priceAdjustmentPolicies</c>, <c>guardrails</c> and/or <c>drivers</c>.</summary>
    public List<string> Kinds { get; set; } = [];

    /// <summary>The Pricing Dates that may be affected. Null means no limit, which is what Grula sends today.</summary>
    public DateTime? AffectedFrom { get; set; }

    public DateTime? AffectedTo { get; set; }

    public bool IsTest => Type == "webhook.test";
}
