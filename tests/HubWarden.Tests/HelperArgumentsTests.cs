using HubWarden.Core.Elevation;

namespace HubWarden.Tests;

public class HelperArgumentsTests
{
    [Fact]
    public void Build_then_parse_round_trips()
    {
        var line = HelperArguments.Build(ElevatedCommand.CreateRestorePoint, ["HubWarden: test"]);
        Assert.Equal("CreateRestorePoint \"HubWarden: test\"", line);

        Assert.True(HelperArguments.TryParse(["CreateRestorePoint", "HubWarden: test"], out var command, out var args));
        Assert.Equal(ElevatedCommand.CreateRestorePoint, command);
        Assert.Equal(["HubWarden: test"], args);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("createrestorepoint")]
    [InlineData("cmd.exe")]
    [InlineData("")]
    public void Parse_rejects_unknown_or_numeric_commands(string command)
    {
        Assert.False(HelperArguments.TryParse([command], out _, out _));
    }

    [Theory]
    [InlineData("a\" & calc.exe")]
    [InlineData("ends with backslash\\")]
    [InlineData("line\nbreak")]
    public void Parse_rejects_dangerous_arguments(string argument)
    {
        Assert.False(HelperArguments.TryParse(["CreateRestorePoint", argument], out _, out _));
        Assert.Throws<ArgumentException>(() => HelperArguments.Build(ElevatedCommand.CreateRestorePoint, [argument]));
    }

    [Fact]
    public void Parse_rejects_too_many_or_too_long_arguments()
    {
        Assert.False(HelperArguments.TryParse(["CreateRestorePoint", .. Enumerable.Repeat("x", 9)], out _, out _));
        Assert.False(HelperArguments.TryParse(["CreateRestorePoint", new string('x', 257)], out _, out _));
    }

    [Fact]
    public void Parse_rejects_empty_argv()
    {
        Assert.False(HelperArguments.TryParse([], out _, out _));
    }
}

public class DriverUpdateArgumentsTests
{
    private static string[] Ids(int count) => Enumerable.Range(0, count).Select(_ => Guid.NewGuid().ToString()).ToArray();

    [Fact]
    public void Update_ids_round_trip_through_the_helper_command_line()
    {
        var ids = Ids(13);
        var arguments = DriverUpdateArguments.Pack(ids);
        Assert.Equal(3, arguments.Count);

        var line = HelperArguments.Build(ElevatedCommand.InstallDriverUpdates, arguments);
        Assert.StartsWith("InstallDriverUpdates \"", line, StringComparison.Ordinal);
        Assert.True(HelperArguments.TryParse(["InstallDriverUpdates", .. arguments], out var command, out var parsed));
        Assert.Equal(ElevatedCommand.InstallDriverUpdates, command);
        Assert.True(DriverUpdateArguments.TryUnpack(parsed, out var unpacked));
        Assert.Equal(ids, unpacked);
    }

    [Theory]
    [InlineData("C:\\Windows\\evil.inf")]
    [InlineData("https://example.com/driver.cab")]
    [InlineData("0b6f6f2e-1d3a-4c0e-9f4e-5c1b2a3d4e5f,calc.exe")]
    [InlineData("{0b6f6f2e-1d3a-4c0e-9f4e-5c1b2a3d4e5f}")]
    [InlineData("")]
    public void Helper_accepts_only_bare_update_ids(string argument)
    {
        Assert.False(DriverUpdateArguments.TryUnpack([argument], out _));
    }

    [Fact]
    public void Pack_refuses_empty_too_many_or_invalid_ids()
    {
        Assert.Throws<ArgumentException>(() => DriverUpdateArguments.Pack([]));
        Assert.Throws<ArgumentException>(() => DriverUpdateArguments.Pack(Ids(DriverUpdateArguments.MaxUpdates + 1)));
        Assert.Throws<ArgumentException>(() => DriverUpdateArguments.Pack(["not-a-guid"]));
        Assert.Single(DriverUpdateArguments.Pack(Ids(DriverUpdateArguments.MaxUpdates)).Take(1));
    }

    [Fact]
    public void Clean_registry_takes_only_fix_fingerprints()
    {
        var packed = RegistryFixArguments.Pack(["0123456789ab", "ba9876543210"]);
        var line = HelperArguments.Build(ElevatedCommand.CleanRegistry, packed);

        Assert.Equal("CleanRegistry \"0123456789ab,ba9876543210\"", line);
        Assert.True(HelperArguments.TryParse(["CleanRegistry", .. packed], out var command, out var args));
        Assert.Equal(ElevatedCommand.CleanRegistry, command);
        Assert.True(RegistryFixArguments.TryUnpack(args, out var ids));
        Assert.Equal(["0123456789ab", "ba9876543210"], ids);
        Assert.False(RegistryFixArguments.TryUnpack([@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet"], out _));
    }

    [Fact]
    public void Restore_registry_backup_takes_only_a_timestamp_id()
    {
        Assert.True(HelperArguments.TryParse(["RestoreRegistryBackup", "20261216-230501"], out var command, out var args));
        Assert.Equal(ElevatedCommand.RestoreRegistryBackup, command);
        Assert.True(HubWarden.Modules.Registry.RegistryBackups.IsValidId(args[0]));
        Assert.False(HubWarden.Modules.Registry.RegistryBackups.IsValidId(@"..\..\Windows\evil"));
        Assert.False(HubWarden.Modules.Registry.RegistryBackups.IsValidId(@"C:\Users\x\evil.reg"));
    }
}
