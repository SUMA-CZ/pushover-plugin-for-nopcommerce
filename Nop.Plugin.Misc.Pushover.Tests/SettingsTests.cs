using AwesomeAssertions;
using Nop.Core.Domain.Logging;
using Nop.Plugin.Misc.Pushover.Domain;
using Nop.Plugin.Misc.Pushover.Services;
using NUnit.Framework;

namespace Nop.Plugin.Misc.Pushover.Tests;

[TestFixture]
public class SettingsTests
{
    [Test]
    public void Installed_event_alerts_match_the_spec()
    {
        var alerts = PushoverDefaults.DefaultEventAlerts();

        alerts.Select(a => (a.Type, a.Enabled, a.Priority, a.Sound)).Should().Equal(
            (EventAlertType.OrderPlaced, true, AlertPriority.Normal, ""),
            (EventAlertType.OrderPaid, true, AlertPriority.Normal, ""),
            (EventAlertType.OrderCancelled, true, AlertPriority.Normal, ""),
            (EventAlertType.OrderRefunded, true, AlertPriority.Normal, ""),
            (EventAlertType.ShipmentSent, false, AlertPriority.Normal, ""),
            (EventAlertType.ShipmentDelivered, false, AlertPriority.Normal, ""),
            (EventAlertType.CustomerRegistered, false, AlertPriority.Normal, ""));
    }

    [Test]
    public void Installed_rule_is_errors_high_on()
    {
        PushoverDefaults.DefaultLogRules().Should().ContainSingle().Which.Should().BeEquivalentTo(
            new LogRule { Name = "Errors", MinLevel = LogLevel.Error, Contains = "", Priority = AlertPriority.High, Sound = "", Enabled = true });
    }

    [Test]
    public void Rules_and_alerts_survive_the_json_round_trip()
    {
        var settings = new PushoverSettings();
        var rules = new List<LogRule>
        {
            new() { Name = "Mute", MinLevel = LogLevel.Debug, Contains = "noise", Priority = AlertPriority.DoNotSend, Sound = "", Enabled = true },
            new() { Name = "GoPay", MinLevel = LogLevel.Warning, Contains = "[GoPay]", Priority = AlertPriority.High, Sound = "siren", Enabled = false }
        };
        settings.SetLogRules(rules);
        var alerts = PushoverDefaults.DefaultEventAlerts();
        alerts[2].Sound = "magic";
        alerts[2].Enabled = false;
        settings.SetEventAlerts(alerts);

        settings.GetLogRules().Should().BeEquivalentTo(rules, o => o.WithStrictOrdering());
        settings.GetEventAlerts().Should().BeEquivalentTo(alerts, o => o.WithStrictOrdering());
        settings.LogRulesJson.Should().Contain("\"DoNotSend\"");
    }

    [Test]
    public void Missing_or_broken_lists_fall_back_to_defaults()
    {
        var settings = new PushoverSettings { EventAlertsJson = "not json", LogRulesJson = null };

        settings.GetEventAlerts().Should().BeEquivalentTo(PushoverDefaults.DefaultEventAlerts());
        settings.GetLogRules().Should().BeEmpty();
    }

    [TestCase(true, "t", "u", true)]
    [TestCase(false, "t", "u", false)]
    [TestCase(true, "", "u", false)]
    [TestCase(true, "t", " ", false)]
    public void Plugin_is_active_only_when_on_with_both_keys(bool enabled, string token, string user, bool active)
    {
        new PushoverSettings { Enabled = enabled, AppToken = token, UserKey = user }.IsActive().Should().Be(active);
    }

    [Test]
    public void Every_resource_key_used_in_code_exists()
    {
        var keys = PushoverResources.English.Keys.ToHashSet();
        var used = new[]
        {
            "Alert.OrderPlaced", "Alert.OrderPaid", "Alert.OrderCancelled", "Alert.OrderRefunded", "Alert.ShipmentSent",
            "Alert.ShipmentDelivered", "Alert.CustomerRegistered", "Alert.WithCustomerName", "Alert.WithCount", "LogAlert.Title",
            "Summary.Text", "Suppressed.Repeat", "Suppressed.Cap", "Error.QuotaPaused", "Error.KeysRejected", "Test.Text"
        };
        keys.Should().Contain(used.Select(k => PushoverDefaults.ResourcePrefix + k));

        foreach (var value in Enum.GetValues<EventAlertType>())
            keys.Should().Contain($"{PushoverResources.EnumPrefix}.Domain.{nameof(EventAlertType)}.{value}");
        foreach (var value in Enum.GetValues<AlertPriority>())
            keys.Should().Contain($"{PushoverResources.EnumPrefix}.Domain.{nameof(AlertPriority)}.{value}");
        foreach (var value in Enum.GetValues<MessageKind>())
            keys.Should().Contain($"{PushoverResources.EnumPrefix}.Domain.{nameof(MessageKind)}.{value}");
        foreach (var value in Enum.GetValues<MessageStatus>())
            keys.Should().Contain($"{PushoverResources.EnumPrefix}.Domain.{nameof(MessageStatus)}.{value}");
    }

    [Test]
    public void Cutting_never_splits_a_surrogate_pair()
    {
        var text = new string('a', 1022) + "😀" + "tail";

        var cut = TextLimits.Cut(text, 1024);

        cut.Length.Should().BeLessThanOrEqualTo(1024);
        cut.Should().EndWith(TextLimits.Ellipsis);
        char.IsHighSurrogate(cut[^2]).Should().BeFalse();
    }
}
