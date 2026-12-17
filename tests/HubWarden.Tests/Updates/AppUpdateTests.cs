using System.Net;
using System.Security.Cryptography;
using HubWarden.Presentation.Updates;

namespace HubWarden.Tests.Updates;

public sealed class AppUpdateTests
{
    private static readonly byte[] Installer = "fake installer"u8.ToArray();
    private static readonly string InstallerSha = Convert.ToHexStringLower(SHA256.HashData(Installer));

    internal static string Release(string tag, bool pre = false, bool draft = false, string? sha = null, string? url = null, string? name = null)
    {
        var v = tag.TrimStart('v');
        name ??= $"HubWarden-Setup-{v}-x64.exe";
        url ??= $"https://github.com/Abriel-FR/HubWarden/releases/download/{tag}/{name}";
        return $$"""
            {"tag_name":"{{tag}}","draft":{{(draft ? "true" : "false")}},"prerelease":{{(pre ? "true" : "false")}},
             "html_url":"https://github.com/Abriel-FR/HubWarden/releases/tag/{{tag}}",
             "assets":[{"name":"SHA256SUMS.txt","browser_download_url":"x","digest":"sha256:{{new string('0', 64)}}"},
                       {"name":"{{name}}","browser_download_url":"{{url}}","digest":"sha256:{{sha ?? InstallerSha}}"}]}
            """;
    }

    private static string List(params string[] releases) => "[" + string.Join(',', releases) + "]";

    [Fact]
    public void Newest_higher_version_is_picked()
    {
        var json = List(Release("v1.0.0"), Release("v1.1.0"), Release("v0.9.0"));
        var update = AppUpdate.PickNewest(json, new Version(1, 0, 0));

        Assert.NotNull(update);
        Assert.Equal(new Version(1, 1, 0), update.Version);
        Assert.Equal("HubWarden-Setup-1.1.0-x64.exe", update.InstallerName);
        Assert.Equal(InstallerSha, update.InstallerSha256);
    }

    [Fact]
    public void Same_or_older_version_gives_nothing()
    {
        Assert.Null(AppUpdate.PickNewest(List(Release("v1.0.0")), new Version(1, 0, 0)));
        Assert.Null(AppUpdate.PickNewest("[]", new Version(1, 0, 0)));
        Assert.Null(AppUpdate.PickNewest("{}", new Version(1, 0, 0)));
    }

    [Fact]
    public void Previews_only_count_while_running_a_preview_and_drafts_never()
    {
        var json = List(Release("v1.2.0", pre: true), Release("v1.1.0", draft: true));
        Assert.Null(AppUpdate.PickNewest(json, new Version(1, 0, 0)));
        Assert.Equal(new Version(1, 2, 0), AppUpdate.PickNewest(json, new Version(0, 3, 5))!.Version);
    }

    [Theory]
    [InlineData("https://evil.example/HubWarden-Setup-1.1.0-x64.exe", null, null)]
    [InlineData("https://github.com/someone/HubWarden/releases/download/v1.1.0/HubWarden-Setup-1.1.0-x64.exe", null, null)]
    [InlineData(null, "NOT-A-HASH", null)]
    [InlineData(null, null, "HubWarden-Setup-1.1.0-x64.msi")]
    public void Installers_from_elsewhere_or_without_a_digest_are_ignored(string? url, string? sha, string? name)
    {
        var json = List(Release("v1.1.0", sha: sha, url: url, name: name));
        Assert.Null(AppUpdate.PickNewest(json, new Version(1, 0, 0)));
    }

    [Theory]
    [InlineData("1.2.3", 1, 2, 3)]
    [InlineData("0.3.5-beta+abc", 0, 3, 5)]
    [InlineData("garbage", 0, 0, 0)]
    public void Version_text_is_read(string text, int major, int minor, int build) =>
        Assert.Equal(new Version(major, minor, build), AppUpdate.ParseVersion(text));

    [Fact]
    public async Task Download_is_kept_only_when_the_checksum_matches()
    {
        var dir = Path.Join(Path.GetTempPath(), "hw-upd-" + Guid.NewGuid().ToString("N"));
        try
        {
            var good = AppUpdate.PickNewest(List(Release("v1.1.0")), new Version(1, 0, 0))!;
            using var http = new HttpClient(new Stub(Installer));
            var service = new AppUpdateService(http, dir);

            var path = await service.DownloadAsync(good, null, TestContext.Current.CancellationToken);
            Assert.True(await AppUpdateService.IsIntactAsync(path, good.InstallerSha256, TestContext.Current.CancellationToken));

            await File.WriteAllTextAsync(path, "tampered", TestContext.Current.CancellationToken);
            Assert.False(await AppUpdateService.IsIntactAsync(path, good.InstallerSha256, TestContext.Current.CancellationToken));

            var bad = good with { InstallerName = "HubWarden-Setup-1.1.1-x64.exe", InstallerSha256 = new string('a', 64) };
            await Assert.ThrowsAsync<InvalidDataException>(() => service.DownloadAsync(bad, null, TestContext.Current.CancellationToken));
            Assert.Empty(Directory.GetFiles(Path.Join(dir, "Updates"), "HubWarden-Setup-1.1.1*"));
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    // Serves the same body to every request; the responses it hands out are disposed with it.
    private sealed class Stub(byte[] body) : HttpMessageHandler
    {
        private readonly List<HttpResponseMessage> _responses = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(body) };
            _responses.Add(response);
            return Task.FromResult(response);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _responses.ForEach(r => r.Dispose());
            }

            base.Dispose(disposing);
        }
    }
}
