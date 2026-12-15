using HubWarden.Modules.Disk;

namespace HubWarden.Tests.Disk;

public class ProtectedPathsTests
{
    private static readonly ProtectedPaths Rules = new(
        [@"C:\Windows", @"C:\Program Files", @"D:\Apps\Program Files"],
        [@"C:\Users\jeremie", @"C:\Users", @"C:\Users\jeremie\AppData"]);

    [Theory]
    [InlineData(@"C:\")]
    [InlineData(@"D:")]
    [InlineData(@"C:\Windows")]
    [InlineData(@"C:\WINDOWS\System32\drivers")]
    [InlineData(@"C:\Program Files (x86)\App")]
    [InlineData(@"C:\ProgramData\Microsoft")]
    [InlineData(@"C:\pagefile.sys")]
    [InlineData(@"E:\$Recycle.Bin\S-1-5")]
    [InlineData(@"E:\System Volume Information")]
    [InlineData(@"D:\Apps\Program Files\Tool\tool.exe")]
    [InlineData(@"C:\Users")]
    [InlineData(@"C:\Users\jeremie\")]
    [InlineData(@"C:\Users\jeremie\AppData")]
    [InlineData("")]
    public void System_and_profile_items_are_protected(string path) => Assert.NotNull(Rules.Reason(path));

    [Theory]
    [InlineData(@"C:\Users\jeremie\Videos\film.mkv")]
    [InlineData(@"C:\Users\jeremie\Downloads")]
    [InlineData(@"C:\Users\jeremie\AppData\Local\Temp\big.tmp")]
    [InlineData(@"D:\Games\old")]
    [InlineData(@"C:\Windows.old.backup\file.txt")]
    [InlineData(@"C:\folder\pagefile.sys")]
    public void User_items_can_go_to_the_recycle_bin(string path) => Assert.Null(Rules.Reason(path));
}
