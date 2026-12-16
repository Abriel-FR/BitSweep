using HubWarden.Modules.Registry;

namespace HubWarden.Tests.Registry;

public sealed class PathResolverTests
{
    private static readonly FakeFiles Files = new(@"C:\Windows\System32\rundll32.exe", @"C:\Windows\System32\ctfmon.exe", @"C:\Windows\SysWOW64\rundll32.exe");
    private readonly PathResolver _resolver = TestEnvironment.Resolver(Files);

    [Theory]
    [InlineData("\"C:\\Program Files\\App\\app.exe\" --minimized", @"C:\Program Files\App\app.exe")]
    [InlineData(@"C:\Program Files\App\app.exe --minimized", @"C:\Program Files\App\app.exe")]
    [InlineData(@"C:\Program Files\My App\app.exe", @"C:\Program Files\My App\app.exe")]
    [InlineData(@"%ProgramFiles%\App\app.exe", @"C:\Program Files\App\app.exe")]
    [InlineData(@"\SystemRoot\System32\drivers\old.sys", @"C:\Windows\System32\drivers\old.sys")]
    [InlineData(@"System32\drivers\old.sys", @"C:\Windows\System32\drivers\old.sys")]
    [InlineData(@"\??\C:\Tools\driver.sys", @"C:\Tools\driver.sys")]
    [InlineData(@"rundll32.exe C:\Users\abriel\AppData\Local\x.dll,Run", @"C:\Users\abriel\AppData\Local\x.dll")]
    [InlineData("C:\\Windows\\System32\\rundll32.exe \"C:\\Program Files\\A\\b.dll\",Start", @"C:\Program Files\A\b.dll")]
    [InlineData("ctfmon.exe", @"C:\Windows\System32\ctfmon.exe")]
    public void Resolves_the_started_file(string command, string expected) =>
        Assert.Equal(expected, _resolver.Resolve(command));

    [Theory]
    [InlineData("")]
    [InlineData("unknown.exe")]
    [InlineData(@"%NOT_A_VARIABLE%\app.exe")]
    [InlineData(@"\\server\share\app.exe")]
    [InlineData(@"bin\app.exe")]
    [InlineData("\"C:\\unterminated.exe")]
    public void Returns_null_when_unsure(string command) => Assert.Null(_resolver.Resolve(command));

    [Fact]
    public void A_32_bit_entry_uses_the_x86_folders()
    {
        Assert.Equal(@"C:\Windows\SysWOW64\x.dll", _resolver.Resolve(@"C:\Windows\System32\x.dll", wow: true));
        Assert.Equal(@"C:\Program Files (x86)\App\a.dll", _resolver.Resolve(@"%ProgramFiles%\App\a.dll", wow: true));
        Assert.Equal(@"C:\Windows\System32\x.dll", _resolver.Resolve(@"C:\Windows\Sysnative\x.dll", wow: true));
    }

    [Theory]
    [InlineData(@"C:\Users\other\AppData\Roaming\x.exe", true)]
    [InlineData(@"C:\ProgramData\Vendor\x.dll", true)]
    [InlineData(@"C:\Program Files\Vendor\x.dll", false)]
    [InlineData(@"C:\Windows\System32\x.dll", false)]
    public void Knows_folders_a_standard_user_can_write(string path, bool expected) =>
        Assert.Equal(expected, _resolver.IsUserWritable(path));
}
