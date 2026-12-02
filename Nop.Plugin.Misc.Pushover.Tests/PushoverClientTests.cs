using System.Net;
using System.Text;
using AwesomeAssertions;
using Nop.Plugin.Misc.Pushover.Services;
using NUnit.Framework;

namespace Nop.Plugin.Misc.Pushover.Tests;

[TestFixture]
public class PushoverClientTests
{
    private const string Token = "atokenatokenatokenatokenatoken";
    private const string User = "ukeyukeyukeyukeyukeyukeyukeyu";

    private sealed class FakeHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _answer;

        public FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> answer) => _answer = answer;

        public HttpRequestMessage Request { get; private set; }
        public Dictionary<string, string> Form { get; private set; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            if (request.Content != null)
            {
                var body = await request.Content.ReadAsStringAsync(cancellationToken);
                Form = body.Split('&', StringSplitOptions.RemoveEmptyEntries)
                    .Select(p => p.Split('=', 2))
                    .ToDictionary(p => WebUtility.UrlDecode(p[0]), p => WebUtility.UrlDecode(p.Length > 1 ? p[1] : string.Empty));
            }
            return _answer(request);
        }
    }

    private static HttpResponseMessage Answer(HttpStatusCode status, string json, long? remaining = null, long? reset = null)
    {
        var response = new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        if (remaining.HasValue)
        {
            response.Headers.Add("X-Limit-App-Limit", "10000");
            response.Headers.Add("X-Limit-App-Remaining", remaining.Value.ToString());
        }
        if (reset.HasValue)
            response.Headers.Add("X-Limit-App-Reset", reset.Value.ToString());
        return response;
    }

    private static (PushoverClient client, FakeHandler handler) Create(Func<HttpRequestMessage, HttpResponseMessage> answer)
    {
        var handler = new FakeHandler(answer);
        return (new PushoverClient(new HttpClient(handler)), handler);
    }

    private static PushoverRequest Request(string title = "Shop", string message = "New order 1", int priority = 0, string sound = null, string url = null) =>
        new(Token, User, title, message, url, priority, sound);

    [Test]
    public async Task Success_posts_the_fields_and_reads_the_quota()
    {
        var (client, handler) = Create(_ => Answer(HttpStatusCode.OK, """{"status":1,"request":"x"}""", 7400, 1798761600));

        var result = await client.SendAsync(Request(priority: 1, sound: "magic", url: "https://shop/Admin/Order/Edit/1"));

        result.Outcome.Should().Be(SendOutcome.Sent);
        result.QuotaRemaining.Should().Be(7400);
        result.QuotaLimit.Should().Be(10000);
        result.QuotaResetUtc.Should().Be(DateTimeOffset.FromUnixTimeSeconds(1798761600).UtcDateTime);
        handler.Request.Method.Should().Be(HttpMethod.Post);
        handler.Request.RequestUri!.ToString().Should().Be("https://api.pushover.net/1/messages.json");
        handler.Form.Should().Contain(new Dictionary<string, string>
        {
            ["token"] = Token, ["user"] = User, ["title"] = "Shop", ["message"] = "New order 1",
            ["priority"] = "1", ["sound"] = "magic", ["url"] = "https://shop/Admin/Order/Edit/1"
        });
        handler.Form.Should().NotContainKey("html");
    }

    [Test]
    public async Task Normal_priority_and_default_sound_send_neither_field()
    {
        var (client, handler) = Create(_ => Answer(HttpStatusCode.OK, """{"status":1}"""));

        await client.SendAsync(Request());

        handler.Form.Should().NotContainKey("priority");
        handler.Form.Should().NotContainKey("sound");
        handler.Form.Should().NotContainKey("url");
    }

    [Test]
    public async Task Long_texts_are_cut_to_pushovers_limits()
    {
        var (client, handler) = Create(_ => Answer(HttpStatusCode.OK, """{"status":1}"""));

        await client.SendAsync(Request(new string('t', 300), new string('m', 2000), url: "https://x/" + new string('u', 600)));

        handler.Form["title"].Length.Should().Be(250);
        handler.Form["message"].Length.Should().Be(1024);
        handler.Form["message"].Should().EndWith(TextLimits.Ellipsis);
        handler.Form["url"].Length.Should().Be(512);
    }

    [Test]
    public async Task Rejection_returns_pushovers_error_text()
    {
        var (client, _) = Create(_ => Answer(HttpStatusCode.BadRequest,
            """{"user":"invalid","errors":["user identifier is not a valid user, group, or subscribed user key"],"status":0}""", 7399));

        var result = await client.SendAsync(Request());

        result.Outcome.Should().Be(SendOutcome.KeysRejected);
        result.Error.Should().Be("user identifier is not a valid user, group, or subscribed user key");
        result.QuotaRemaining.Should().Be(7399);
    }

    [Test]
    public async Task Server_error_is_retried_later()
    {
        var (client, _) = Create(_ => Answer(HttpStatusCode.InternalServerError, "<html>oops</html>"));

        var result = await client.SendAsync(Request());

        result.Outcome.Should().Be(SendOutcome.RetryLater);
        result.Error.Should().Be("HTTP 500 InternalServerError");
    }

    [Test]
    public async Task No_answer_is_retried_later()
    {
        var (client, _) = Create(_ => throw new HttpRequestException("Connection refused (api.pushover.net:443)"));

        var result = await client.SendAsync(Request());

        result.Outcome.Should().Be(SendOutcome.RetryLater);
        result.Error.Should().Contain("Connection refused");
    }

    [Test]
    public async Task Timeout_is_retried_later()
    {
        var (client, _) = Create(_ => throw new TaskCanceledException("timeout"));

        var result = await client.SendAsync(Request());

        result.Outcome.Should().Be(SendOutcome.RetryLater);
    }

    [Test]
    public async Task Quota_used_up_reports_the_reset_time()
    {
        var (client, _) = Create(_ => Answer((HttpStatusCode)429, """{"errors":["application has exceeded its monthly limit"],"status":0}""", 0, 1798761600));

        var result = await client.SendAsync(Request());

        result.Outcome.Should().Be(SendOutcome.QuotaExceeded);
        result.QuotaResetUtc.Should().Be(new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        result.Error.Should().Contain("monthly limit");
    }

    [Test]
    public async Task Keys_never_appear_in_the_error_text()
    {
        var (client, _) = Create(_ => Answer(HttpStatusCode.BadRequest, $$"""{"errors":["token {{Token}} is invalid for user {{User}}"],"status":0}"""));

        var result = await client.SendAsync(Request());

        result.Error.Should().NotContain(Token).And.NotContain(User).And.Contain("***");
    }

    [Test]
    public async Task Empty_message_is_replaced_by_the_title()
    {
        var (client, handler) = Create(_ => Answer(HttpStatusCode.OK, """{"status":1}"""));

        await client.SendAsync(Request(message: "  "));

        handler.Form["message"].Should().Be("Shop");
    }

    [Test]
    public async Task Sounds_are_read_for_the_token()
    {
        var (client, handler) = Create(_ => Answer(HttpStatusCode.OK, """{"sounds":{"pushover":"Pushover (default)","magic":"Magic","mysound":"My sound"},"status":1}"""));

        var result = await client.GetSoundsAsync(Token);

        result.Error.Should().BeNull();
        result.Sounds.Should().Contain(new Dictionary<string, string> { ["pushover"] = "Pushover (default)", ["magic"] = "Magic", ["mysound"] = "My sound" });
        handler.Request.RequestUri!.ToString().Should().Be($"https://api.pushover.net/1/sounds.json?token={Token}");
    }

    [Test]
    public async Task Sounds_failure_returns_an_error_and_no_list()
    {
        var (client, _) = Create(_ => Answer(HttpStatusCode.BadRequest, """{"token":"invalid","errors":["application token is invalid"],"status":0}"""));

        var result = await client.GetSoundsAsync(Token);

        result.Sounds.Should().BeEmpty();
        result.Error.Should().Be("application token is invalid");
    }

    [TestCase("<html>login</html>")]
    [TestCase("")]
    [TestCase("[]")]
    [TestCase("{}")]
    public async Task Answer_200_that_is_not_pushovers_is_retried_later(string body)
    {
        var (client, _) = Create(_ => Answer(HttpStatusCode.OK, body));

        (await client.SendAsync(Request())).Outcome.Should().Be(SendOutcome.RetryLater);
    }

    [Test]
    public async Task Answer_200_with_status_0_is_rejected()
    {
        var (client, _) = Create(_ => Answer(HttpStatusCode.OK, """{"status":0,"errors":["no"]}"""));

        var result = await client.SendAsync(Request());

        result.Outcome.Should().Be(SendOutcome.Rejected);
        result.Error.Should().Be("no");
    }

    [TestCase("token")]
    [TestCase("user")]
    public async Task Invalid_key_is_told_apart_from_other_rejections(string field)
    {
        var (client, _) = Create(_ => Answer(HttpStatusCode.BadRequest, $$"""{"{{field}}":"invalid","errors":["x"],"status":0}"""));

        (await client.SendAsync(Request())).Outcome.Should().Be(SendOutcome.KeysRejected);
    }

    [TestCase("[]")]
    [TestCase("null")]
    public async Task Sounds_answer_that_is_not_an_object_returns_an_error(string body)
    {
        var (client, _) = Create(_ => Answer(HttpStatusCode.OK, body));

        var result = await client.GetSoundsAsync(Token);

        result.Sounds.Should().BeEmpty();
        result.Error.Should().NotBeNullOrEmpty();
    }
}
