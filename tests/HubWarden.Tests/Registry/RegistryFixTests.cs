using HubWarden.Core.Elevation;
using HubWarden.Modules.Registry;

namespace HubWarden.Tests.Registry;

public sealed class RegistryFixTests
{
    private const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Clsid = @"Software\Classes\CLSID";
    private const string Winlogon = @"Software\Microsoft\Windows NT\CurrentVersion\Winlogon";
    private static readonly string[] Lines = ["a", "b"];

    [Fact]
    public void A_backup_holds_whole_keys_and_single_values_in_reg_format()
    {
        var registry = new FakeRegistry()
            .Set(RegistryRoot.CurrentUser, Run, "Old \"App\"", @"C:\Old\old.exe")
            .Set(RegistryRoot.CurrentUser, Run, "Other", @"C:\Keep\keep.exe")
            .Set(RegistryRoot.LocalMachine, $@"{Clsid}\{{AA}}", string.Empty, "Old Player")
            .Set(RegistryRoot.LocalMachine, $@"{Clsid}\{{AA}}", "Flags", 0x2a)
            .Set(RegistryRoot.LocalMachine, $@"{Clsid}\{{AA}}", "Big", 5L)
            .Set(RegistryRoot.LocalMachine, $@"{Clsid}\{{AA}}", "Lines", Lines)
            .Set(RegistryRoot.LocalMachine, $@"{Clsid}\{{AA}}", "Bin", new byte[] { 1, 255 })
            .Set(RegistryRoot.LocalMachine, $@"{Clsid}\{{AA}}\InprocServer32", string.Empty, @"C:\Old\player.ax");

        var text = RegFile.Write(
            registry,
            [
                new RegistryTarget(RegistryRoot.CurrentUser, Run, "Old \"App\"", RegistryAction.DeleteValue),
                new RegistryTarget(RegistryRoot.LocalMachine, $@"{Clsid}\{{AA}}", null, RegistryAction.DeleteKey),
            ],
            "2 entries removed: Old App, Old Player");

        Assert.StartsWith("Windows Registry Editor Version 5.00\r\n", text, StringComparison.Ordinal);
        Assert.Equal("2 entries removed: Old App, Old Player", RegFile.ReadTitle(text));
        Assert.Contains("[HKEY_CURRENT_USER\\Software\\Microsoft\\Windows\\CurrentVersion\\Run]\r\n\"Old \\\"App\\\"\"=\"C:\\\\Old\\\\old.exe\"\r\n", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Other", text, StringComparison.Ordinal);
        Assert.Contains("@=\"Old Player\"", text, StringComparison.Ordinal);
        Assert.Contains("\"Flags\"=dword:0000002a", text, StringComparison.Ordinal);
        Assert.Contains("\"Big\"=hex(b):05,00,00,00,00,00,00,00", text, StringComparison.Ordinal);
        Assert.Contains("\"Lines\"=hex(7):61,00,00,00,62,00,00,00,00,00", text, StringComparison.Ordinal);
        Assert.Contains("\"Bin\"=hex:01,ff", text, StringComparison.Ordinal);
        Assert.Contains("[HKEY_LOCAL_MACHINE\\Software\\Classes\\CLSID\\{AA}\\InprocServer32]", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Fixes_apply_each_action_and_report_nothing_failed()
    {
        var registry = new FakeRegistry()
            .Set(RegistryRoot.CurrentUser, Run, "OldApp", @"C:\Old\old.exe")
            .Set(RegistryRoot.LocalMachine, $@"{Clsid}\{{AA}}\InprocServer32", string.Empty, @"C:\Old\a.dll")
            .Set(RegistryRoot.LocalMachine, Winlogon, "Shell", @"C:\Old\shell.exe");
        var files = new FakeFiles();
        var issues = new RegistryScanner(registry, files, TestEnvironment.Resolver(files)).Scan(null, TestContext.Current.CancellationToken);
        var editor = new FakeEditor(registry);

        Assert.Empty(RegistryFixer.Apply(editor, issues));

        Assert.False(registry.Exists(RegistryRoot.LocalMachine, $@"{Clsid}\{{AA}}"));
        Assert.Null(registry.Value(RegistryRoot.CurrentUser, Run, "OldApp"));
        Assert.Equal("explorer.exe", registry.Value(RegistryRoot.LocalMachine, Winlogon, "Shell"));
        Assert.Empty(new RegistryScanner(registry, files, TestEnvironment.Resolver(files)).Scan(null, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(RegistryRoot.LocalMachine, @"SYSTEM\CurrentControlSet\Services", null, RegistryAction.DeleteKey)]
    [InlineData(RegistryRoot.LocalMachine, @"Software\Classes\CLSID", null, RegistryAction.DeleteKey)]
    [InlineData(RegistryRoot.LocalMachine, @"SYSTEM\CurrentControlSet\Control", null, RegistryAction.DeleteKey)]
    [InlineData(RegistryRoot.CurrentUser, @"SYSTEM\CurrentControlSet\Services\x", null, RegistryAction.DeleteKey)]
    [InlineData(RegistryRoot.LocalMachine, @"SYSTEM\CurrentControlSet\Services\..\Control", null, RegistryAction.DeleteKey)]
    [InlineData(RegistryRoot.LocalMachine, @"Software\Microsoft\Windows NT\CurrentVersion\Winlogonx", "Shell", RegistryAction.ResetValue)]
    public void Fixes_outside_the_scanned_places_are_refused(RegistryRoot root, string path, string? value, RegistryAction action)
    {
        var target = new RegistryTarget(root, path, value, action, "x");
        Assert.False(RegistryFixer.IsAllowed(target));

        var registry = new FakeRegistry();
        var editor = new FakeEditor(registry);
        var issue = new RegistryIssue(RegistryCategory.Com, RegistryRisk.SafeToRemove, "x", "x", "x", null, false, [target]);
        Assert.Single(RegistryFixer.Apply(editor, [issue]));
        Assert.Empty(editor.Calls);
    }

    [Fact]
    public void Entries_the_helper_could_not_remove_are_hidden_except_startup_hooks()
    {
        RegistryIssue Issue(RegistryCategory category, string path) =>
            new(category, RegistryRisk.SafeToRemove, path, "x", "x", null, false, [new RegistryTarget(RegistryRoot.LocalMachine, path, null, RegistryAction.DeleteKey)]);
        var com = Issue(RegistryCategory.Com, @"Software\Classes\CLSID\{1}");
        var hook = Issue(RegistryCategory.Persistence, @"Software\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\a.exe");
        var other = Issue(RegistryCategory.Com, @"Software\Classes\CLSID\{2}");

        var shown = RegistryModule.HideUnremovable([com, hook, other], new HashSet<string> { com.FixId, hook.FixId });

        Assert.Equal([hook, other], shown);
    }

    [Fact]
    public void Fix_ids_are_short_stable_fingerprints()
    {
        var target = new RegistryTarget(RegistryRoot.CurrentUser, Run, "OldApp", RegistryAction.DeleteValue);
        var a = new RegistryIssue(RegistryCategory.Startup, RegistryRisk.SafeToRemove, "OldApp", "why", "cmd", null, false, [target]);
        var b = a with { Explanation = "other text" };

        Assert.Matches("^[0-9a-f]{12}$", a.FixId);
        Assert.Equal(a.FixId, b.FixId);
    }

    [Fact]
    public void Fix_arguments_round_trip_and_reject_anything_else()
    {
        var ids = Enumerable.Range(0, 40).Select(i => i.ToString("x12", System.Globalization.CultureInfo.InvariantCulture)).ToList();

        var packed = RegistryFixArguments.Pack(ids);

        Assert.Equal(3, packed.Count);
        Assert.All(packed, p => Assert.True(p.Length <= HelperArguments.MaxArgumentLength));
        Assert.True(RegistryFixArguments.TryUnpack(packed, out var unpacked));
        Assert.Equal(ids, unpacked);
        Assert.False(RegistryFixArguments.TryUnpack([@"HKLM\SYSTEM"], out _));
        Assert.False(RegistryFixArguments.TryUnpack(["ABCDEF012345"], out _));
        Assert.Throws<ArgumentException>(() => RegistryFixArguments.Pack([]));
        Assert.Throws<ArgumentException>(() => RegistryFixArguments.Pack(Enumerable.Range(0, RegistryFixArguments.MaxFixes + 1)
            .Select(i => i.ToString("x12", System.Globalization.CultureInfo.InvariantCulture))));
    }

    [Fact]
    public void Names_that_could_inject_lines_in_a_backup_are_refused()
    {
        var registry = new FakeRegistry()
            .Set(RegistryRoot.CurrentUser, Run, "x\r\n[HKEY_LOCAL_MACHINE\\Evil]", @"C:\Old\old.exe");
        var bad = new RegistryTarget(RegistryRoot.CurrentUser, Run, "x\r\n[HKEY_LOCAL_MACHINE\\Evil]", RegistryAction.DeleteValue);

        Assert.Throws<InvalidDataException>(() => RegFile.Write(registry, [bad], "t"));
        Assert.False(RegistryFixer.IsAllowed(bad));
        Assert.False(RegistryFixer.IsAllowed(new RegistryTarget(RegistryRoot.LocalMachine, @"Software\Classes\CLSID\{a]b}", null, RegistryAction.DeleteKey)));
    }

    [Theory]
    [InlineData("20261216-230501", true)]
    [InlineData(@"..\..\evil", false)]
    [InlineData("20261216-230501.reg", false)]
    public void Backup_ids_are_timestamps_only(string id, bool valid) => Assert.Equal(valid, RegistryBackups.IsValidId(id));
}
