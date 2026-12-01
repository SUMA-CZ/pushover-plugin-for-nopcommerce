using Nop.Data;
using Nop.Plugin.Misc.Pushover.Domain;

namespace Nop.Plugin.Misc.Pushover.Services;

/// <summary>
/// Adds alerts to the outbox. Makes no call to Pushover (EVT-6)
/// </summary>
public class AlertQueue
{
    private readonly IRepository<PushoverMessage> _messageRepository;

    public AlertQueue(IRepository<PushoverMessage> messageRepository)
    {
        _messageRepository = messageRepository;
    }

    public static PushoverMessage Create(MessageKind kind, string title, string text, string url, AlertPriority priority,
        string sound, DateTime nowUtc) => new()
    {
        Kind = kind,
        Title = TextLimits.Cut(title, PushoverDefaults.TitleMaxLength),
        Text = TextLimits.Cut(text, PushoverDefaults.TextMaxLength),
        Url = TextLimits.CutUrl(url),
        Priority = (int)priority,
        Sound = sound ?? string.Empty,
        Status = MessageStatus.Queued,
        Count = 1,
        CreatedOnUtc = nowUtc
    };

    public Task QueueAsync(MessageKind kind, string title, string text, string url, AlertPriority priority, string sound) =>
        _messageRepository.InsertAsync(Create(kind, title, text, url, priority, sound, DateTime.UtcNow), false);

    public Task QueueAsync(IList<PushoverMessage> messages) =>
        messages.Count == 0 ? Task.CompletedTask : _messageRepository.InsertAsync(messages, false);
}
