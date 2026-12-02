using Nop.Core;

namespace Nop.Plugin.Misc.Pushover.Domain;

/// <summary>
/// One alert: a row of the outbox, which is also the history
/// </summary>
public class PushoverMessage : BaseEntity
{
    public int KindId { get; set; }

    public string Title { get; set; }

    /// <summary>
    /// Text without the repeat count; the count is added when the message is sent
    /// </summary>
    public string Text { get; set; }

    public string Url { get; set; }

    public int Priority { get; set; }

    /// <summary>
    /// Pushover sound name; empty means the recipient's default
    /// </summary>
    public string Sound { get; set; }

    public int StatusId { get; set; }

    public int Attempts { get; set; }

    /// <summary>
    /// Number of identical alerts this row stands for (FLD-1); of a summary: the number of suppressed alerts (FLD-3)
    /// </summary>
    public int Count { get; set; }

    public string Error { get; set; }

    public DateTime CreatedOnUtc { get; set; }

    public DateTime? SentOnUtc { get; set; }

    public MessageKind Kind
    {
        get => (MessageKind)KindId;
        set => KindId = (int)value;
    }

    public MessageStatus Status
    {
        get => (MessageStatus)StatusId;
        set => StatusId = (int)value;
    }
}
