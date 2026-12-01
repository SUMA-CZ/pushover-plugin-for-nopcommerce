using AwesomeAssertions;
using Nop.Core.Domain.Logging;
using Nop.Plugin.Misc.Pushover.Domain;
using Nop.Plugin.Misc.Pushover.Services;
using NUnit.Framework;

namespace Nop.Plugin.Misc.Pushover.Tests;

[TestFixture]
public class LogRulesTests
{
    private static readonly DateTime _now = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    private static LogEntry Entry(int id, LogLevel level, string message, int minutesAgo = 1) =>
        new(id, level, message, _now.AddMinutes(-minutesAgo));

    private static LogRule Rule(string name, LogLevel level, AlertPriority priority = AlertPriority.High, string contains = "", bool enabled = true) =>
        new() { Name = name, MinLevel = level, Priority = priority, Contains = contains, Enabled = enabled };

    [Test]
    public void Default_rule_sends_errors_and_fatal_only()
    {
        var rules = PushoverDefaults.DefaultLogRules();
        var entries = new[]
        {
            Entry(1, LogLevel.Information, "info"),
            Entry(2, LogLevel.Warning, "warning"),
            Entry(3, LogLevel.Error, "error"),
            Entry(4, LogLevel.Fatal, "fatal")
        };

        var matches = LogRules.Select(entries, rules, true, _now);

        matches.Select(m => m.Entry.Id).Should().Equal(3, 4);
        matches.Should().AllSatisfy(m => m.Rule.Priority.Should().Be(AlertPriority.High));
    }

    [Test]
    public void First_enabled_matching_rule_decides()
    {
        var rules = new[]
        {
            Rule("disabled", LogLevel.Debug, AlertPriority.Lowest, enabled: false),
            Rule("gopay", LogLevel.Warning, AlertPriority.Normal, "[GoPay]"),
            Rule("errors", LogLevel.Error, AlertPriority.High)
        };

        LogRules.FirstMatch(rules, LogLevel.Error, "[GoPay] Payment 123 failed")!.Name.Should().Be("gopay");
        LogRules.FirstMatch(rules, LogLevel.Warning, "[GoPay] slow answer")!.Name.Should().Be("gopay");
        LogRules.FirstMatch(rules, LogLevel.Error, "Something else")!.Name.Should().Be("errors");
        LogRules.FirstMatch(rules, LogLevel.Warning, "Something else").Should().BeNull();
    }

    [Test]
    public void Contains_ignores_case()
    {
        var rules = new[] { Rule("r", LogLevel.Debug, contains: "timeout") };

        LogRules.FirstMatch(rules, LogLevel.Debug, "Request TIMEOUT at gateway").Should().NotBeNull();
    }

    [Test]
    public void Do_not_send_rule_mutes_a_message_above_a_broader_rule()
    {
        var rules = new List<LogRule>
        {
            Rule("noisy", LogLevel.Debug, AlertPriority.DoNotSend, "known noise"),
            Rule("errors", LogLevel.Error)
        };
        var entries = new[] { Entry(1, LogLevel.Error, "A known noise happened"), Entry(2, LogLevel.Error, "Real problem") };

        LogRules.Select(entries, rules, true, _now).Select(m => m.Entry.Id).Should().Equal(2);
    }

    [Test]
    public void Entry_matching_no_rule_is_not_sent()
    {
        LogRules.Select([Entry(1, LogLevel.Fatal, "x")], [], true, _now).Should().BeEmpty();
    }

    [Test]
    public void Own_entries_are_never_sent()
    {
        var rules = new[] { Rule("all", LogLevel.Debug) };
        var entries = new[] { Entry(1, LogLevel.Error, "[Pushover] 2 alert(s) could not be sent: HTTP 500"), Entry(2, LogLevel.Error, "x [Pushover]") };

        LogRules.Select(entries, rules, true, _now).Select(m => m.Entry.Id).Should().Equal(2);
    }

    [Test]
    public void Not_found_entries_are_skipped_only_while_the_switch_is_on()
    {
        var rules = new[] { Rule("errors", LogLevel.Error) };
        var entries = new[] { Entry(1, LogLevel.Error, "Error 404. The requested page (/x) was not found") };

        LogRules.Select(entries, rules, true, _now).Should().BeEmpty();
        LogRules.Select(entries, rules, false, _now).Should().HaveCount(1);
    }

    [Test]
    public void Not_found_switch_applies_before_any_rule()
    {
        var rules = new[] { Rule("404s", LogLevel.Error, contains: "Error 404") };
        var entries = new[] { Entry(1, LogLevel.Error, "Error 404. The requested page (/x) was not found") };

        LogRules.Select(entries, rules, true, _now).Should().BeEmpty();
    }

    [Test]
    public void Entries_older_than_the_backlog_limit_are_skipped()
    {
        var rules = new[] { Rule("errors", LogLevel.Error) };
        var entries = new[]
        {
            Entry(1, LogLevel.Error, "old", PushoverDefaults.BacklogLimitMinutes + 1),
            Entry(2, LogLevel.Error, "recent", PushoverDefaults.BacklogLimitMinutes - 1)
        };

        LogRules.Select(entries, rules, true, _now).Select(m => m.Entry.Id).Should().Equal(2);
    }

    [Test]
    public void Presets_match_the_prefixes_of_the_known_plugins()
    {
        PushoverDefaults.Presets.Should().BeEquivalentTo(new[]
        {
            new LogRulePreset("Payments.GoPay", "GoPay", "[GoPay]"),
            new LogRulePreset("Suma.Shipping.Zaslat", "Zaslat", "[Zaslat]")
        });

        var zaslat = PushoverDefaults.Presets.Single(p => p.Name == "Zaslat");
        var rules = new[] { Rule(zaslat.Name, LogLevel.Error, AlertPriority.High, zaslat.Prefix) };
        LogRules.FirstMatch(rules, LogLevel.Error, "[Zaslat] Creating the order at Zaslat failed").Should().NotBeNull();
        LogRules.FirstMatch(rules, LogLevel.Error, "[GoPay] x").Should().BeNull();
    }
}
