using AwesomeAssertions;
using Nop.Plugin.Misc.Pushover.Services;
using NUnit.Framework;

namespace Nop.Plugin.Misc.Pushover.Tests;

[TestFixture]
public class FloodGuardTests
{
    private static readonly DateTime _t0 = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly HashSet<(string, string)> _none = [];

    private static GuardItem Item(int id, string text, int priority = 0, int secondsAfter = 0, string title = "Shop", int count = 1) =>
        new(id, title, text, priority, _t0.AddSeconds(secondsAfter == 0 ? id : secondsAfter), count);

    [Test]
    public void Identical_alerts_are_sent_as_one_with_the_count()
    {
        var items = Enumerable.Range(1, 50).Select(i => Item(i, "Error: database timeout"));

        var decision = FloodGuard.Decide(items, _none, 10);

        decision.Send.Should().ContainSingle();
        decision.Send[0].Id.Should().Be(1);
        decision.Send[0].Count.Should().Be(50);
        decision.Send[0].MergedIds.Should().BeEquivalentTo(Enumerable.Range(2, 49));
        decision.CapSuppressedCount.Should().Be(0);
    }

    [Test]
    public void Same_text_with_another_title_is_not_identical()
    {
        var decision = FloodGuard.Decide([Item(1, "x", title: "A"), Item(2, "x", title: "B")], _none, 10);

        decision.Send.Should().HaveCount(2);
    }

    [Test]
    public void Collapse_keeps_the_highest_priority_and_earlier_counts()
    {
        var decision = FloodGuard.Decide([Item(1, "x", 0, count: 3), Item(2, "x", 1)], _none, 10);

        decision.Send.Should().ContainSingle().Which.Should().BeEquivalentTo(new GuardSend(1, 4, 1, [2]));
    }

    [Test]
    public void Alert_sent_within_the_repeat_window_is_suppressed()
    {
        var recent = new HashSet<(string, string)> { ("Shop", "x") };

        var decision = FloodGuard.Decide([Item(1, "x"), Item(2, "x"), Item(3, "y")], recent, 10);

        decision.SuppressedAsRepeat.Should().BeEquivalentTo([1, 2]);
        decision.Send.Select(s => s.Id).Should().Equal(3);
    }

    [Test]
    public void Cap_sends_higher_priority_first_then_older_and_summarises_the_rest()
    {
        var items = Enumerable.Range(1, 30).Select(i => Item(i, $"error {i}", i == 25 ? 1 : 0)).ToList();

        var decision = FloodGuard.Decide(items, _none, 10);

        decision.Send.Select(s => s.Id).Should().Equal(25, 1, 2, 3, 4, 5, 6, 7, 8, 9);
        decision.SuppressedByCap.Should().BeEquivalentTo(Enumerable.Range(10, 15).Concat(Enumerable.Range(26, 5)));
        decision.CapSuppressedCount.Should().Be(20);
        decision.SummaryPriority.Should().Be(0);
    }

    [Test]
    public void Summary_counts_merged_alerts_and_takes_their_highest_priority()
    {
        var items = new[] { Item(1, "a", 1), Item(2, "b", 0), Item(3, "b", 1), Item(4, "c", -1), Item(5, "c", -1) };

        var decision = FloodGuard.Decide(items, _none, 1);

        decision.Send.Select(s => s.Id).Should().Equal(1);
        decision.SuppressedByCap.Should().BeEquivalentTo([2, 3, 4, 5]);
        decision.CapSuppressedCount.Should().Be(4);
        decision.SummaryPriority.Should().Be(1);
    }

    [Test]
    public void Unique_alerts_are_neither_merged_nor_repeats()
    {
        var recent = new HashSet<(string, string)> { ("Shop", "x") };

        var decision = FloodGuard.Decide([Item(1, "x") with { Unique = true }, Item(2, "x") with { Unique = true }], recent, 10);

        decision.Send.Select(s => s.Id).Should().Equal(1, 2);
        decision.SuppressedAsRepeat.Should().BeEmpty();
    }

    [Test]
    public void Nothing_queued_gives_nothing()
    {
        var decision = FloodGuard.Decide([], _none, 10);

        decision.Send.Should().BeEmpty();
        decision.CapSuppressedCount.Should().Be(0);
    }
}
