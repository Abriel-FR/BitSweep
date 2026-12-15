using Hubwarden.Core.Elevation;

namespace Hubwarden.Tests;

public class HelperArgumentsTests
{
    [Fact]
    public void Build_then_parse_round_trips()
    {
        var line = HelperArguments.Build(ElevatedCommand.CreateRestorePoint, ["Hubwarden: test"]);
        Assert.Equal("CreateRestorePoint \"Hubwarden: test\"", line);

        Assert.True(HelperArguments.TryParse(["CreateRestorePoint", "Hubwarden: test"], out var command, out var args));
        Assert.Equal(ElevatedCommand.CreateRestorePoint, command);
        Assert.Equal(["Hubwarden: test"], args);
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
