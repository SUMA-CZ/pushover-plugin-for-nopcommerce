using System.Linq.Expressions;
using System.Net;
using System.Reflection;
using System.Text;
using AwesomeAssertions;
using Nop.Core;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Logging;
using Nop.Core.Domain.Stores;
using Nop.Data;
using Nop.Plugin.Misc.Pushover.Domain;
using Nop.Plugin.Misc.Pushover.Services;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Stores;
using NUnit.Framework;

namespace Nop.Plugin.Misc.Pushover.Tests;

/// <summary>
/// Whole sender runs against in-memory tables and a fake Pushover
/// </summary>
[TestFixture]
public class SenderTaskTests
{
    #region Fakes

    /// <summary>
    /// Any interface: calls go to the handler; a null result becomes the default of the return type
    /// </summary>
    public class Fake : DispatchProxy
    {
        private Func<MethodInfo, object[], object> _handler;

        public static T Of<T>(Func<MethodInfo, object[], object> handler = null) where T : class
        {
            var proxy = Create<T, Fake>();
            ((Fake)(object)proxy)._handler = handler ?? ((_, _) => null);
            return proxy;
        }

        protected override object Invoke(MethodInfo method, object[] args)
        {
            var value = _handler(method, args);
            var type = method!.ReturnType;
            if (type == typeof(void))
                return null;
            if (type == typeof(Task))
                return Task.CompletedTask;
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Task<>))
            {
                var result = type.GetGenericArguments()[0];
                value ??= result.IsValueType ? Activator.CreateInstance(result) : null;
                return typeof(Task).GetMethod(nameof(Task.FromResult))!.MakeGenericMethod(result).Invoke(null, [value]);
            }
            return value ?? (type.IsValueType ? Activator.CreateInstance(type) : null);
        }
    }

    private static IRepository<T> Repository<T>(List<T> rows) where T : BaseEntity => Fake.Of<IRepository<T>>((method, args) =>
    {
        void Insert(T row)
        {
            row.Id = rows.Count == 0 ? 1 : rows.Max(r => r.Id) + 1;
            rows.Add(row);
        }

        switch (method.Name)
        {
            case "get_Table":
                return rows.AsQueryable();
            case "InsertAsync" when args[0] is T row:
                Insert(row);
                break;
            case "InsertAsync":
                foreach (var row in (IList<T>)args[0])
                    Insert(row);
                break;
            case "DeleteAsync" when args[0] is Expression<Func<T, bool>> predicate:
                return rows.RemoveAll(new Predicate<T>(predicate.Compile()));
            case "DeleteAsync":
                foreach (var row in (IList<T>)args[0])
                    rows.Remove(row);
                break;
        }
        return null;
    });

    private sealed class FakePushover : HttpMessageHandler
    {
        public Func<string, (HttpStatusCode Status, string Body)> Answer { get; set; } = _ => Ok;
        public List<string> Messages { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var form = await request.Content!.ReadAsStringAsync(cancellationToken);
            var message = WebUtility.UrlDecode(form.Split('&').Single(p => p.StartsWith("message="))["message=".Length..]);
            Messages.Add(message);
            var (status, body) = Answer(message);
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }

    #endregion

    private static readonly (HttpStatusCode, string) Ok = (HttpStatusCode.OK, """{"status":1}""");
    private static readonly (HttpStatusCode, string) Down = (HttpStatusCode.ServiceUnavailable, "");

    private PushoverSettings _settings;
    private List<PushoverMessage> _messages;
    private List<Log> _log;
    private List<string> _saved;
    private Dictionary<string, string> _resources;
    private FakePushover _pushover;

    [SetUp]
    public void SetUp()
    {
        _settings = new PushoverSettings
        {
            Enabled = true, AppToken = "t", UserKey = "u", PushesPerRun = 10, RepeatWindowMinutes = 10, HistoryDays = 30
        };
        _settings.SetLogRules(PushoverDefaults.DefaultLogRules());
        _messages = [];
        _log = [];
        _saved = [];
        _resources = [];
        _pushover = new FakePushover();
    }

    private async Task RunAsync()
    {
        var settingService = Fake.Of<ISettingService>((method, args) =>
        {
            if (method.Name == "LoadSettingAsync")
                return _settings;
            if (method.Name == "SetSettingAsync")
                _saved.Add(((string)args[0]).Split('.')[1]);
            return null;
        });
        var localization = Fake.Of<ILocalizationService>((method, args) =>
            method.Name == "GetResourceAsync" && args.Length == 5
                ? _resources.GetValueOrDefault((string)args[0], (string)args[3])
                : method.Name == "GetLocalizedEnumAsync" ? args[0].ToString() : null);
        var languages = Fake.Of<ILanguageService>((method, _) =>
            method.Name == "GetAllLanguagesAsync" ? new List<Language> { new() { Id = 1 } } : null);
        var stores = Fake.Of<IStoreService>((method, _) =>
            method.Name == "GetAllStoresAsync" ? new List<Store> { new() { Id = 1, Name = "Shop", Url = "https://shop/" } } : null);

        var messages = Repository(_messages);
        await new SenderTask(new AlertQueue(messages), new AlertTexts(languages, localization, stores, new LocalizationSettings()),
            Fake.Of<ILogger>(), Repository(_log), messages, settingService, new PushoverClient(new HttpClient(_pushover))).ExecuteAsync();
    }

    private PushoverMessage Queue(string text, MessageKind kind = MessageKind.Log, AlertPriority priority = AlertPriority.Normal)
    {
        var message = AlertQueue.Create(kind, "Shop", text, "", priority, null, DateTime.UtcNow);
        message.Id = _messages.Count + 1;
        _messages.Add(message);
        return message;
    }

    private void AddLog(int id, string text, double minutesAgo = 0) => _log.Add(new Log
    {
        Id = id, LogLevelId = (int)LogLevel.Error, ShortMessage = text, CreatedOnUtc = DateTime.UtcNow.AddMinutes(-minutesAgo)
    });

    private int Count(MessageStatus status) => _messages.Count(m => m.Status == status);

    [Test]
    public async Task Broken_resource_falls_back_to_english_and_sends_everything_once()
    {
        _resources[PushoverDefaults.ResourcePrefix + "Alert.WithCount"] = "{0} {2}";
        Queue("a");
        Queue("b");
        Queue("b");

        await RunAsync();
        await RunAsync();

        _pushover.Messages.Should().Equal("a", "b (2×)");
        Count(MessageStatus.Sent).Should().Be(2);
    }

    [Test]
    public async Task Status_is_saved_after_each_push()
    {
        Queue("a");
        Queue("b");
        _pushover.Answer = message => message == "b" ? throw new InvalidOperationException("crash") : Ok;

        await RunAsync();

        _messages.Select(m => m.Status).Should().Equal(MessageStatus.Sent, MessageStatus.Queued);
    }

    [Test]
    public async Task Scan_position_is_saved_even_when_sending_crashes()
    {
        AddLog(7, "boom");
        _pushover.Answer = _ => throw new InvalidOperationException("crash");

        await RunAsync();

        _settings.LastLogId.Should().Be(7);
        _saved.Should().Contain([nameof(PushoverSettings.LastLogId), nameof(PushoverSettings.LastLogScanTicks)]);
    }

    [Test]
    public async Task Run_stops_at_the_first_message_without_an_answer()
    {
        for (var i = 0; i < 15; i++)
            Queue($"error {i}");
        _pushover.Answer = _ => Down;

        await RunAsync();

        _pushover.Messages.Should().ContainSingle();
        Count(MessageStatus.Queued).Should().Be(15);
        Count(MessageStatus.Suppressed).Should().Be(0);
    }

    [Test]
    public async Task Cap_applies_again_when_pushover_is_back()
    {
        for (var i = 0; i < 15; i++)
            Queue($"error {i}");
        _pushover.Answer = _ => Down;
        await RunAsync();
        _pushover.Answer = _ => Ok;

        await RunAsync();

        Count(MessageStatus.Suppressed).Should().Be(5);
        _pushover.Messages[^1].Should().Be("5 more alerts suppressed");
    }

    [Test]
    public async Task Waiting_summary_keeps_its_number_and_takes_the_new_one()
    {
        for (var i = 0; i < 13; i++)
            Queue($"error {i}");
        _pushover.Answer = message => message.Contains("suppressed") ? Down : Ok;
        await RunAsync();
        for (var i = 20; i < 32; i++)
            Queue($"error {i}");
        _pushover.Answer = _ => Ok;

        await RunAsync();

        _pushover.Messages[^1].Should().Be("5 more alerts suppressed");
        _messages.Where(m => m.Kind == MessageKind.Summary).Should().ContainSingle().Which.Status.Should().Be(MessageStatus.Sent);
    }

    [Test]
    public async Task Event_alerts_are_never_repeats()
    {
        Queue("New customer registered", MessageKind.Event);
        Queue("New customer registered", MessageKind.Event);
        await RunAsync();
        Queue("New customer registered", MessageKind.Event);

        await RunAsync();

        Count(MessageStatus.Sent).Should().Be(3);
    }

    [Test]
    public async Task Repeated_log_alert_is_suppressed()
    {
        Queue("a");
        await RunAsync();
        Queue("a");

        await RunAsync();

        _pushover.Messages.Should().Equal("a");
        Count(MessageStatus.Suppressed).Should().Be(1);
    }

    [Test]
    public async Task Refused_keys_stop_all_sending()
    {
        Queue("a");
        Queue("b");
        _pushover.Answer = _ => (HttpStatusCode.BadRequest, """{"token":"invalid","errors":["application token is invalid"],"status":0}""");
        await RunAsync();
        Queue("c");

        await RunAsync();

        _pushover.Messages.Should().Equal("a");
        _settings.KeysRejected.Should().BeTrue();
        _saved.Should().Contain(nameof(PushoverSettings.KeysRejected));
        Count(MessageStatus.Failed).Should().Be(3);
    }

    [Test]
    public async Task Quota_used_up_fails_the_rest()
    {
        Queue("a");
        Queue("b");
        _pushover.Answer = _ => (HttpStatusCode.TooManyRequests, """{"errors":["limit"],"status":0}""");

        await RunAsync();

        _pushover.Messages.Should().Equal("a");
        _settings.PausedUntilUtc.Should().NotBeNull();
        Count(MessageStatus.Failed).Should().Be(2);
    }

    [Test]
    public async Task Count_of_a_long_text_is_not_cut_off()
    {
        var text = new string('x', 1024);
        Queue(text);
        Queue(text);

        await RunAsync();

        _pushover.Messages.Single().Length.Should().Be(1024);
        _pushover.Messages.Single().Should().EndWith("… (2×)");
    }

    [Test]
    public async Task Deleting_the_newest_log_entry_pushes_nothing_again()
    {
        _settings.RepeatWindowMinutes = 0;
        AddLog(1, "old", 5);
        AddLog(2, "new", 4);
        await RunAsync();
        _log.RemoveAll(l => l.Id == 2);

        await RunAsync();

        _pushover.Messages.Should().Equal("old", "new");
        _settings.LastLogId.Should().Be(1);
    }

    [Test]
    public async Task Entries_after_clearing_the_log_are_pushed()
    {
        AddLog(50, "old", 5);
        await RunAsync();
        _log.Clear();
        AddLog(1, "fresh");

        await RunAsync();

        _pushover.Messages.Should().Equal("old", "fresh");
    }
}
