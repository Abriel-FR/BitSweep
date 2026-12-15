using Hubwarden.Core.Restore;

namespace Hubwarden.Tests;

public class RestorePointDescriptionTests
{
    [Fact]
    public void Adds_prefix()
    {
        Assert.Equal("Hubwarden: Before driver update", RestorePointDescription.Normalize("  Before driver update "));
    }

    [Fact]
    public void Defaults_when_blank()
    {
        Assert.Equal("Hubwarden: Maintenance", RestorePointDescription.Normalize("   "));
    }

    [Fact]
    public void Strips_quotes_backslashes_and_control_chars_and_truncates()
    {
        var result = RestorePointDescription.Normalize("a\"b\\c\td" + new string('x', 200));
        Assert.StartsWith("Hubwarden: abcd", result, StringComparison.Ordinal);
        Assert.Equal(RestorePointDescription.MaxLength, result.Length);
    }
}
