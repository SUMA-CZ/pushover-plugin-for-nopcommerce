namespace Nop.Plugin.Misc.Pushover.Services;

/// <summary>
/// A queued alert as the flood guard sees it. A unique one is never identical to another (event alerts)
/// </summary>
public record GuardItem(int Id, string Title, string Text, int Priority, DateTime CreatedOnUtc, int Count = 1, bool Unique = false);

/// <summary>
/// One push: the row that is sent, the rows merged into it and the total count (FLD-1)
/// </summary>
public record GuardSend(int Id, int Count, int Priority, IReadOnlyList<int> MergedIds);

public class GuardDecision
{
    /// <summary>
    /// Pushes to send, in sending order
    /// </summary>
    public List<GuardSend> Send { get; } = [];

    /// <summary>
    /// Rows identical to an alert sent within the repeat window (FLD-2)
    /// </summary>
    public List<int> SuppressedAsRepeat { get; } = [];

    /// <summary>
    /// Rows over the cap (FLD-3)
    /// </summary>
    public List<int> SuppressedByCap { get; } = [];

    /// <summary>
    /// Number of alerts suppressed by the cap, counting merged repeats; 0 when no summary is needed
    /// </summary>
    public int CapSuppressedCount { get; set; }

    /// <summary>
    /// Priority of the summary push: the highest of the alerts it stands for
    /// </summary>
    public int SummaryPriority { get; set; }
}

/// <summary>
/// Collapse, repeat window and cap (FLD-1 to FLD-3), per sender run. Pure: no database, no HTTP
/// </summary>
public static class FloodGuard
{
    /// <param name="queued">Rows waiting in this run</param>
    /// <param name="recentlySent">Title and text of not unique alerts sent within the repeat window</param>
    /// <param name="cap">Pushes per run</param>
    public static GuardDecision Decide(IEnumerable<GuardItem> queued, ISet<(string Title, string Text)> recentlySent, int cap)
    {
        var decision = new GuardDecision();
        cap = Math.Max(cap, 1);

        var groups = queued
            .GroupBy(item => (Title: item.Title ?? string.Empty, Text: item.Text ?? string.Empty, UniqueId: item.Unique ? item.Id : 0))
            .Select(group =>
            {
                var ordered = group.OrderBy(i => i.CreatedOnUtc).ThenBy(i => i.Id).ToList();
                return new
                {
                    Key = group.Key,
                    First = ordered[0],
                    Merged = ordered.Skip(1).Select(i => i.Id).ToList(),
                    All = ordered.Select(i => i.Id).ToList(),
                    Count = ordered.Sum(i => Math.Max(i.Count, 1)),
                    Priority = ordered.Max(i => i.Priority)
                };
            })
            .ToList();

        var candidates = new List<(GuardSend send, DateTime created, IList<int> all)>();
        foreach (var group in groups)
        {
            if (group.Key.UniqueId == 0 && recentlySent.Contains((group.Key.Title, group.Key.Text)))
            {
                decision.SuppressedAsRepeat.AddRange(group.All);
                continue;
            }
            candidates.Add((new GuardSend(group.First.Id, group.Count, group.Priority, group.Merged), group.First.CreatedOnUtc, group.All));
        }

        var ordered = candidates
            .OrderByDescending(c => c.send.Priority)
            .ThenBy(c => c.created)
            .ThenBy(c => c.send.Id)
            .ToList();

        decision.Send.AddRange(ordered.Take(cap).Select(c => c.send));

        var overCap = ordered.Skip(cap).ToList();
        if (overCap.Count > 0)
        {
            decision.SuppressedByCap.AddRange(overCap.SelectMany(c => c.all));
            decision.CapSuppressedCount = overCap.Sum(c => c.send.Count);
            decision.SummaryPriority = overCap.Max(c => c.send.Priority);
        }

        return decision;
    }
}
