using HubWarden.Core.Logging;

namespace HubWarden.Tests;

public sealed class AppLogTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("hw-log-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    [Fact]
    public void Writes_one_file_per_day_with_timings()
    {
        var log = AppLog.Create(_folder, new Clock(new DateTimeOffset(2026, 12, 16, 20, 0, 0, TimeSpan.Zero)));

        using (var timing = log.Time("drivers", "read"))
        {
            timing.Details = "devices=212";
        }

        var text = File.ReadAllText(Path.Join(_folder, "hubwarden-20261216.log"));
        Assert.Matches(@"^2026-12-16T20:00:00\.000\+00:00 INFO  \[drivers\] read done in \d+ ms devices=212", text);
    }

    [Fact]
    public void Keeps_exception_type_and_hresult_but_not_its_message()
    {
        var log = AppLog.Create(_folder, new Clock(DateTimeOffset.UnixEpoch));

        log.Error("disk", "scan failed", new IOException(@"C:\Users\someone\secret.txt is locked"));

        var text = File.ReadAllText(log.CurrentFile!);
        Assert.Contains("System.IO.IOException 0x", text, StringComparison.Ordinal);
        Assert.DoesNotContain("secret", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Start_deletes_days_older_than_a_week()
    {
        File.WriteAllText(Path.Join(_folder, "hubwarden-20261201.log"), "old");
        File.WriteAllText(Path.Join(_folder, "hubwarden-20261212.log"), "recent");

        var log = AppLog.Create(_folder, new Clock(new DateTimeOffset(2026, 12, 16, 9, 0, 0, TimeSpan.Zero)));
        log.DeleteOldDays();

        Assert.False(File.Exists(Path.Join(_folder, "hubwarden-20261201.log")));
        Assert.True(File.Exists(Path.Join(_folder, "hubwarden-20261212.log")));
    }
}
