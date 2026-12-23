using System.Net;
using Purgo.Core.Updates;

namespace Purgo.Tests.Updates;

public class UpdateCheckerTests
{
    [Theory]
    [InlineData("1.0.0", "0.9.0-m7", true)]
    [InlineData("1.0.0", "1.0.0-rc1", true)]
    [InlineData("1.0.0", "1.0.0", false)]
    [InlineData("0.9.0", "1.0.0", false)]
    [InlineData("1.0.1", "1.0.0", true)]
    [InlineData("1.0.0-rc2", "1.0.0-rc1", true)]
    [InlineData("v1.2", "1.1.9", true)]
    [InlineData("nonsense", "1.0.0", false)]
    public void Compares_versions(string latest, string current, bool newer) =>
        Assert.Equal(newer, UpdateChecker.IsNewer(latest, current));

    [Fact]
    public void Finds_a_newer_release()
    {
        var r = UpdateChecker.Evaluate("""{"tag_name":"v1.0.0","html_url":"https://github.com/arkbullet2626-droid/purgo/releases/tag/v1.0.0","draft":false}""", "0.9.0-m7");
        Assert.Equal("1.0.0", r.Update!.Version);
        Assert.Equal("https://github.com/arkbullet2626-droid/purgo/releases/tag/v1.0.0", r.Update.Url);
    }

    [Fact]
    public void Never_opens_a_link_outside_purgos_releases()
    {
        var r = UpdateChecker.Evaluate("""{"tag_name":"v9.0.0","html_url":"https://example.com/evil"}""", "1.0.0");
        Assert.Equal(UpdateChecker.ReleasesPage, r.Update!.Url);
    }

    [Fact]
    public void Same_version_is_up_to_date() =>
        Assert.True(UpdateChecker.Evaluate("""{"tag_name":"v1.0.0"}""", "1.0.0").UpToDate);

    [Fact]
    public void Bad_json_is_a_problem_not_a_crash() =>
        Assert.NotNull(UpdateChecker.Evaluate("<html>", "1.0.0").Problem);

    [Fact]
    public void Checks_at_most_once_in_twenty_hours()
    {
        var now = DateTimeOffset.UtcNow;
        Assert.True(UpdateChecker.IsDue(null, now));
        Assert.False(UpdateChecker.IsDue(now.AddHours(-2), now));
        Assert.True(UpdateChecker.IsDue(now.AddHours(-21), now));
        Assert.True(UpdateChecker.IsDue(now.AddDays(3), now)); // clock went backwards
    }

    [Fact]
    public async Task Not_found_means_no_release_yet()
    {
        var r = await UpdateChecker.CheckAsync(new Stub(HttpStatusCode.NotFound, ""), "1.0.0");
        Assert.Null(r.Update);
        Assert.NotNull(r.Problem);
    }

    [Fact]
    public async Task Sends_no_personal_data()
    {
        var stub = new Stub(HttpStatusCode.OK, """{"tag_name":"v1.0.0"}""");
        await UpdateChecker.CheckAsync(stub, "1.0.0");
        Assert.Equal(UpdateChecker.LatestReleaseApi, stub.Request!.RequestUri);
        Assert.Equal("Purgo-UpdateCheck", stub.Request.Headers.UserAgent.ToString());
        Assert.False(stub.Request.Headers.Contains("Cookie"));
        Assert.False(stub.Request.Headers.Contains("Authorization"));
    }

    private sealed class Stub(HttpStatusCode code, string body) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(code) { Content = new StringContent(body) });
        }
    }
}
