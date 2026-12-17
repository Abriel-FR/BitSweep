using HubWarden.Modules.Registry;

namespace HubWarden.Tests.Registry;

public sealed class RegistryScannerTests
{
    private const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Services = @"SYSTEM\CurrentControlSet\Services";
    private const string Clsid = @"Software\Classes\CLSID";
    private const string Winlogon = @"Software\Microsoft\Windows NT\CurrentVersion\Winlogon";
    private const string ContextMenu = @"Software\Classes\*\shellex\ContextMenuHandlers";

    private static IReadOnlyList<RegistryIssue> Scan(FakeRegistry registry, FakeFiles files) =>
        new RegistryScanner(registry, files, TestEnvironment.Resolver(files)).Scan();

    [Fact]
    public void A_startup_entry_to_a_deleted_program_is_safe_to_remove()
    {
        var registry = new FakeRegistry()
            .Set(RegistryRoot.CurrentUser, Run, "OldApp", "\"C:\\Program Files\\OldApp\\old.exe\" /tray")
            .Set(RegistryRoot.CurrentUser, Run, "Present", @"C:\Program Files\App\app.exe");

        var issue = Assert.Single(Scan(registry, new FakeFiles(@"C:\Program Files\App\app.exe")));

        Assert.Equal(RegistryCategory.Startup, issue.Category);
        Assert.Equal(RegistryRisk.SafeToRemove, issue.Risk);
        Assert.Equal("OldApp", issue.Name);
        Assert.Equal(@"C:\Program Files\OldApp\old.exe", issue.MissingPath);
        Assert.False(issue.InUserWritableFolder);
        var target = Assert.Single(issue.Targets);
        Assert.Equal(new RegistryTarget(RegistryRoot.CurrentUser, Run, "OldApp", RegistryAction.DeleteValue), target);
    }

    [Fact]
    public void An_entry_windows_protects_is_never_listed()
    {
        var registry = new FakeRegistry()
            .Set(RegistryRoot.LocalMachine, Run, "OldApp", @"C:\Program Files\OldApp\old.exe")
            .Protect(RegistryRoot.LocalMachine, Run);

        Assert.Empty(Scan(registry, new FakeFiles()));
    }

    [Fact]
    public void A_file_that_cannot_be_checked_is_never_reported()
    {
        var registry = new FakeRegistry().Set(RegistryRoot.CurrentUser, Run, "Usb", @"E:\Tools\tool.exe");
        var files = new FakeFiles();
        files.Unknown.Add(@"E:\Tools\tool.exe");

        Assert.Empty(Scan(registry, files));
    }

    [Fact]
    public void A_missing_file_in_a_user_folder_is_flagged_as_hijackable()
    {
        var registry = new FakeRegistry().Set(RegistryRoot.CurrentUser, Run, "Updater", @"C:\Users\abriel\AppData\Local\Gone\update.exe");

        var issue = Assert.Single(Scan(registry, new FakeFiles()));

        Assert.True(issue.InUserWritableFolder);
        Assert.Contains("closes that door", issue.Explanation, StringComparison.Ordinal);
        Assert.Equal(Core.Modules.Severity.Medium, RegistryModule.ToSeverity(issue));
    }

    [Fact]
    public void Orphan_services_and_drivers_are_to_check_and_windows_files_are_skipped()
    {
        var registry = new FakeRegistry()
            .Set(RegistryRoot.LocalMachine, $@"{Services}\OldSvc", "ImagePath", "\"C:\\Program Files\\Old\\svc.exe\"")
            .Set(RegistryRoot.LocalMachine, $@"{Services}\OldSvc", "Type", 0x10)
            .Set(RegistryRoot.LocalMachine, $@"{Services}\OldSvc", "DisplayName", "Old Vendor Service")
            .Set(RegistryRoot.LocalMachine, $@"{Services}\olddrv", "ImagePath", @"\??\C:\Program Files\Old\olddrv.sys")
            .Set(RegistryRoot.LocalMachine, $@"{Services}\olddrv", "Type", 1)
            .Set(RegistryRoot.LocalMachine, $@"{Services}\winDrv", "ImagePath", @"\SystemRoot\System32\drivers\gone.sys")
            .Set(RegistryRoot.LocalMachine, $@"{Services}\winDrv", "Type", 1)
            .Set(RegistryRoot.LocalMachine, $@"{Services}\NoImage", "Type", 1);

        var issues = Scan(registry, new FakeFiles());

        Assert.Equal(2, issues.Count);
        Assert.All(issues, i => Assert.Equal(RegistryRisk.ToCheck, i.Risk));
        var service = Assert.Single(issues, i => i.Category == RegistryCategory.Services);
        Assert.Equal("Old Vendor Service", service.Name);
        Assert.Equal(RegistryAction.DeleteKey, service.Location.Action);
        Assert.Equal($@"{Services}\OldSvc", service.Location.KeyPath);
        Assert.Single(issues, i => i.Category == RegistryCategory.Drivers);
    }

    [Fact]
    public void A_shared_service_is_judged_on_its_service_dll()
    {
        var registry = new FakeRegistry()
            .Set(RegistryRoot.LocalMachine, $@"{Services}\Shared", "ImagePath", @"%SystemRoot%\System32\svchost.exe -k netsvcs")
            .Set(RegistryRoot.LocalMachine, $@"{Services}\Shared", "Type", 0x20)
            .Set(RegistryRoot.LocalMachine, $@"{Services}\Shared\Parameters", "ServiceDll", @"%ProgramFiles%\Vendor\shared.dll");

        var issue = Assert.Single(Scan(registry, new FakeFiles(@"C:\Windows\System32\svchost.exe")));

        Assert.Equal(@"C:\Program Files\Vendor\shared.dll", issue.MissingPath);
    }

    [Fact]
    public void An_orphan_shell_extension_is_reported_once_with_its_com_entry()
    {
        const string id = "{11111111-2222-3333-4444-555555555555}";
        var registry = new FakeRegistry()
            .Set(RegistryRoot.LocalMachine, $@"{ContextMenu}\OldZip", string.Empty, id)
            .Set(RegistryRoot.LocalMachine, $@"{Clsid}\{id}", string.Empty, "OldZip shell extension")
            .Set(RegistryRoot.LocalMachine, $@"{Clsid}\{id}\InprocServer32", string.Empty, @"C:\Program Files\OldZip\ext.dll");

        var issue = Assert.Single(Scan(registry, new FakeFiles()));

        Assert.Equal(RegistryCategory.ShellExtensions, issue.Category);
        Assert.Equal("OldZip", issue.Name);
        Assert.Equal(2, issue.Targets.Count);
        Assert.Equal($@"{Clsid}\{id}", issue.Targets[1].KeyPath);
    }

    [Fact]
    public void An_orphan_com_component_is_safe_to_remove()
    {
        var registry = new FakeRegistry()
            .Set(RegistryRoot.LocalMachine, $@"{Clsid}\{{AAAA}}", string.Empty, "Old Player")
            .Set(RegistryRoot.LocalMachine, $@"{Clsid}\{{AAAA}}\InprocServer32", string.Empty, @"C:\Program Files\Old Player\player.ax")
            .Set(RegistryRoot.LocalMachine, $@"{Clsid}\{{BBBB}}\InprocServer32", string.Empty, "combase.dll")
            .Set(RegistryRoot.LocalMachine, $@"{Clsid}\{{CCCC}}\InprocServer32", string.Empty, @"%SystemRoot%\System32\removed.dll");

        var issue = Assert.Single(Scan(registry, new FakeFiles(@"C:\Windows\System32\combase.dll")));

        Assert.Equal(RegistryCategory.Com, issue.Category);
        Assert.Equal("Old Player", issue.Name);
        Assert.Equal(RegistryRisk.SafeToRemove, issue.Risk);
    }

    [Fact]
    public void Default_persistence_settings_raise_nothing()
    {
        var registry = new FakeRegistry()
            .Set(RegistryRoot.LocalMachine, Winlogon, "Shell", "explorer.exe")
            .Set(RegistryRoot.LocalMachine, Winlogon, "Userinit", @"C:\Windows\system32\userinit.exe,")
            .Set(RegistryRoot.LocalMachine, @"Software\Microsoft\Windows NT\CurrentVersion\Windows", "AppInit_DLLs", @"C:\x.dll")
            .Set(RegistryRoot.LocalMachine, @"Software\Microsoft\Windows NT\CurrentVersion\Windows", "LoadAppInit_DLLs", 0)
            .Set(RegistryRoot.LocalMachine, @"Software\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\app.exe", "MitigationOptions", 1);

        Assert.Empty(Scan(registry, new FakeFiles()));
    }

    [Fact]
    public void Unusual_persistence_is_to_check_with_a_safe_fix()
    {
        var registry = new FakeRegistry()
            .Set(RegistryRoot.LocalMachine, Winlogon, "Shell", @"explorer.exe, C:\ProgramData\x\evil.exe")
            .Set(RegistryRoot.LocalMachine, Winlogon, "Userinit", @"C:\Windows\system32\userinit.exe, C:\ProgramData\x\evil.exe,")
            .Set(RegistryRoot.CurrentUser, Winlogon, "Shell", @"C:\Kiosk\kiosk.exe")
            .Set(RegistryRoot.LocalMachine, @"Software\Microsoft\Windows NT\CurrentVersion\Windows", "AppInit_DLLs", @"C:\ProgramData\x\hook.dll")
            .Set(RegistryRoot.LocalMachine, @"Software\Microsoft\Windows NT\CurrentVersion\Windows", "LoadAppInit_DLLs", 1)
            .Set(RegistryRoot.LocalMachine, @"Software\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\MsMpEng.exe", "Debugger", "svchost.exe");

        var issues = Scan(registry, new FakeFiles());

        Assert.Equal(5, issues.Count);
        Assert.All(issues, i =>
        {
            Assert.Equal(RegistryCategory.Persistence, i.Category);
            Assert.Equal(RegistryRisk.ToCheck, i.Risk);
        });
        var userinit = Assert.Single(issues, i => i.Location.ValueName == "Userinit");
        Assert.Equal(RegistryAction.ResetValue, userinit.Location.Action);
        Assert.Equal(@"C:\Windows\system32\userinit.exe,", userinit.Location.ResetTo);
        Assert.Contains(@"C:\ProgramData\x\evil.exe", userinit.Explanation, StringComparison.Ordinal);
        var ifeo = Assert.Single(issues, i => i.Location.ValueName == "Debugger");
        Assert.Equal("MsMpEng.exe is redirected", ifeo.Name);
        Assert.Equal(RegistryAction.DeleteValue, ifeo.Location.Action);
        var userShell = Assert.Single(issues, i => i.Location.Root == RegistryRoot.CurrentUser);
        Assert.Equal(RegistryAction.DeleteValue, userShell.Location.Action);
    }

    [Fact]
    public void Every_fix_stays_inside_the_scanned_locations()
    {
        var registry = new FakeRegistry()
            .Set(RegistryRoot.CurrentUser, Run, "OldApp", @"C:\Old\old.exe")
            .Set(RegistryRoot.LocalMachine, $@"{Services}\OldSvc", "ImagePath", @"C:\Old\svc.exe")
            .Set(RegistryRoot.LocalMachine, $@"{Clsid}\{{AAAA}}\InprocServer32", string.Empty, @"C:\Old\a.dll")
            .Set(RegistryRoot.LocalMachine, Winlogon, "Shell", @"C:\Old\shell.exe");

        var issues = Scan(registry, new FakeFiles());

        Assert.Equal(4, issues.Count);
        Assert.All(issues.SelectMany(i => i.Targets), t => Assert.Contains(
            RegistryScanner.Locations,
            l => l.Root == t.Root && (t.KeyPath.Equals(l.Path, StringComparison.OrdinalIgnoreCase)
                || t.KeyPath.StartsWith(l.Path + "\\", StringComparison.OrdinalIgnoreCase))));
    }
}
