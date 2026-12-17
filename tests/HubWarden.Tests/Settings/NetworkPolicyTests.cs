using System.Net;
using HubWarden.Core.Network;

namespace HubWarden.Tests.Settings;

// NetworkPolicy is static: these tests must not run alongside each other.
[Collection(nameof(NetworkPolicyTests))]
public sealed class NetworkPolicyTests : IDisposable
{
    private readonly string _log = Path.Join(Path.GetTempPath(), "hw-net-" + Guid.NewGuid().ToString("N"), "downloads.log");

    public NetworkPolicyTests()
    {
        NetworkPolicy.LogPath = _log;
        NetworkPolicy.IsOffline = static () => false;
    }

    public void Dispose()
    {
        NetworkPolicy.LogPath = null;
        NetworkPolicy.IsOffline = static () => false;
        var folder = Path.GetDirectoryName(_log)!;
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Theory]
    [InlineData("https://nvd.nist.gov/feeds/json/cve/2.0/nvdcve-2.0-2024.meta", true)]
    [InlineData("https://API.github.com/repos/x/y/releases", true)]
    [InlineData("http://nvd.nist.gov/feeds", false)]
    [InlineData("https://nvd.nist.gov:8443/feeds", false)]
    [InlineData("https://user@nvd.nist.gov/feeds", false)]
    [InlineData("https://nvd.nist.gov.evil.example/feeds", false)]
    [InlineData("https://example.com/", false)]
    public void Only_listed_https_sites_are_allowed(string url, bool allowed) =>
        Assert.Equal(allowed, NetworkPolicy.IsAllowed(new Uri(url)));

    [Fact]
    public async Task Offline_mode_blocks_before_anything_is_sent()
    {
        var inner = new Recorder(_ => new HttpResponseMessage(HttpStatusCode.OK));
        NetworkPolicy.IsOffline = static () => true;
        using var http = new HttpClient(NetworkPolicy.CreateHandler(inner));

        await Assert.ThrowsAsync<OfflineModeException>(() => http.GetStringAsync(new Uri("https://nvd.nist.gov/a"), TestContext.Current.CancellationToken));

        Assert.Empty(inner.Seen);
        Assert.Contains("blocked: offline mode", await File.ReadAllTextAsync(_log, TestContext.Current.CancellationToken), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Unlisted_site_is_refused()
    {
        var inner = new Recorder(_ => new HttpResponseMessage(HttpStatusCode.OK));
        using var http = new HttpClient(NetworkPolicy.CreateHandler(inner));

        await Assert.ThrowsAsync<HttpRequestException>(() => http.GetStringAsync(new Uri("https://example.com/x"), TestContext.Current.CancellationToken));

        Assert.Empty(inner.Seen);
    }

    [Fact]
    public async Task Each_redirect_hop_is_checked_and_logged_without_query()
    {
        var inner = new Recorder(r => r.RequestUri!.Host == "github.com"
            ? new HttpResponseMessage(HttpStatusCode.Found) { Headers = { Location = new Uri("https://release-assets.githubusercontent.com/f?token=secret") } }
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("ok") });
        using var http = new HttpClient(NetworkPolicy.CreateHandler(inner));

        Assert.Equal("ok", await http.GetStringAsync(new Uri("https://github.com/a/b/releases/download/v1/setup.exe"), TestContext.Current.CancellationToken));

        Assert.Equal(["github.com", "release-assets.githubusercontent.com"], inner.Seen.Select(u => u.Host));
        var log = await File.ReadAllTextAsync(_log, TestContext.Current.CancellationToken);
        Assert.Contains("release-assets.githubusercontent.com/f  200", log, StringComparison.Ordinal);
        Assert.DoesNotContain("secret", log, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Redirect_to_an_unlisted_site_is_refused()
    {
        var inner = new Recorder(_ => new HttpResponseMessage(HttpStatusCode.Found) { Headers = { Location = new Uri("https://example.com/x") } });
        using var http = new HttpClient(NetworkPolicy.CreateHandler(inner));

        await Assert.ThrowsAsync<HttpRequestException>(() => http.GetStringAsync(new Uri("https://github.com/a"), TestContext.Current.CancellationToken));

        Assert.Single(inner.Seen);
    }

    private sealed class Recorder(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        public List<Uri> Seen { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Seen.Add(request.RequestUri!);
            return Task.FromResult(answer(request));
        }
    }
}
