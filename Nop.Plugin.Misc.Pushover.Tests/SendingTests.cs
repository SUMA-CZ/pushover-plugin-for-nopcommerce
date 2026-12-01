using AwesomeAssertions;
using Nop.Plugin.Misc.Pushover.Domain;
using Nop.Plugin.Misc.Pushover.Services;
using NUnit.Framework;

namespace Nop.Plugin.Misc.Pushover.Tests;

[TestFixture]
public class SendingTests
{
    private static readonly DateTime _now = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    private static PushoverMessage Queued() =>
        AlertQueue.Create(MessageKind.Event, "Shop", "New order 1, 100 Kč", "https://shop/Admin/Order/Edit/1", AlertPriority.Normal, "", _now);

    [Test]
    public void Sent_message_is_marked_sent()
    {
        var message = Queued();

        SenderTask.ApplyResult(message, new SendResult(SendOutcome.Sent), _now);

        message.Status.Should().Be(MessageStatus.Sent);
        message.SentOnUtc.Should().Be(_now);
        message.Attempts.Should().Be(1);
        message.Error.Should().BeNull();
    }

    [Test]
    public void Rejected_message_fails_at_once_with_pushovers_text()
    {
        var message = Queued();

        SenderTask.ApplyResult(message, new SendResult(SendOutcome.Rejected, "user identifier is invalid"), _now);

        message.Status.Should().Be(MessageStatus.Failed);
        message.Error.Should().Be("user identifier is invalid");
        message.Attempts.Should().Be(1);
    }

    [Test]
    public void Unanswered_message_stays_queued_until_the_last_attempt()
    {
        var message = Queued();

        for (var attempt = 1; attempt < PushoverDefaults.MaxAttempts; attempt++)
        {
            SenderTask.ApplyResult(message, new SendResult(SendOutcome.RetryLater, "HTTP 503"), _now);
            message.Status.Should().Be(MessageStatus.Queued);
            message.Attempts.Should().Be(attempt);
        }

        SenderTask.ApplyResult(message, new SendResult(SendOutcome.RetryLater, "HTTP 503"), _now);

        message.Status.Should().Be(MessageStatus.Failed);
        message.Attempts.Should().Be(PushoverDefaults.MaxAttempts);
        message.Error.Should().Be("HTTP 503");
    }

    [Test]
    public void Quota_used_up_fails_the_message()
    {
        var message = Queued();

        SenderTask.ApplyResult(message, new SendResult(SendOutcome.QuotaExceeded, "monthly limit"), _now);

        message.Status.Should().Be(MessageStatus.Failed);
    }

    [Test]
    public void Queued_alert_is_cut_to_pushovers_limits()
    {
        var message = AlertQueue.Create(MessageKind.Log, new string('t', 400), new string('m', 5000), "https://x/" + new string('u', 600),
            AlertPriority.High, null, _now);

        message.Title.Length.Should().Be(PushoverDefaults.TitleMaxLength);
        message.Text.Length.Should().Be(PushoverDefaults.TextMaxLength);
        message.Url.Length.Should().Be(PushoverDefaults.UrlMaxLength);
        message.Status.Should().Be(MessageStatus.Queued);
        message.Count.Should().Be(1);
        message.Sound.Should().BeEmpty();
    }
}
