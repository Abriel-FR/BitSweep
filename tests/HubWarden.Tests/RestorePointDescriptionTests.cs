using HubWarden.Core.Restore;

namespace HubWarden.Tests;

public class RestorePointDescriptionTests
{
    [Fact]
    public void Adds_prefix()
    {
        Assert.Equal("HubWarden: Before driver update", RestorePointDescription.Normalize("  Before driver update "));
    }

    [Fact]
    public void Defaults_when_blank()
    {
        Assert.Equal("HubWarden: Maintenance", RestorePointDescription.Normalize("   "));
    }

    [Fact]
    public void Strips_quotes_backslashes_and_control_chars_and_truncates()
    {
        var result = RestorePointDescription.Normalize("a\"b\\c\td" + new string('x', 200));
        Assert.StartsWith("HubWarden: abcd", result, StringComparison.Ordinal);
        Assert.Equal(RestorePointDescription.MaxLength, result.Length);
    }
}
